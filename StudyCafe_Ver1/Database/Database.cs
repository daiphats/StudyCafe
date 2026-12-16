using System.Data;
using Microsoft.Data.SqlClient;

namespace StudyCafe_Ver1;

/// <summary>
/// LỚP 1 – TRUY CẬP CƠ SỞ DỮ LIỆU (DAL), tham khảo cấu trúc lớp Database.cs trong Lab 08.
///
/// Khác biệt nâng cấp so với bản Lab 08 gốc:
/// 1. Dùng Microsoft.Data.SqlClient + async/await để không làm đơ giao diện khi chờ SQL Server.
/// 2. Dùng "await using" thay cho sqlConn.Close() thủ công → tự động đóng kết nối kể cả khi có lỗi.
/// 3. Bắt buộc dùng SqlParameter thay vì nối chuỗi / string.Format → chống SQL Injection và truyền đúng kiểu DateTime/decimal.
/// 4. Hỗ trợ Transaction an toàn (RunInTransactionAsync) → lỗi giữa chừng sẽ tự Rollback, không bị lưu nửa vời.
///
/// Mọi hàm thực thi bên dưới đều tuân theo đúng 4 bước chuẩn ADO.NET:
///   Bước 1: Mở kết nối (SqlConnection.OpenAsync)
///   Bước 2: Gắn câu SQL + tham số (SqlCommand + SqlParameter)
///   Bước 3: Thực thi lấy / ghi dữ liệu (ExecuteReaderAsync / ExecuteNonQueryAsync / ExecuteScalarAsync)
///   Bước 4: Đóng kết nối (await using tự động dọn dẹp khi thoát khối lệnh)
/// </summary>
public class Database
{
    // Các tên SQL Server hay gặp trên máy Windows, thử theo thứ tự giống TaoDatabase.bat.
    // Khi cần đưa DB lên máy chủ khác hoặc đổi tên instance, chỉ cần sửa tại lớp Database này (đúng ưu điểm mô hình 3 lớp).
    static readonly string[] Servers = [@".\SQLEXPRESS", "localhost", @"(localdb)\MSSQLLocalDB"];

    // Lưu lại chuỗi kết nối của máy chủ đầu tiên kết nối được tới database StudyCafe
    // để các lần truy vấn sau mở kết nối ngay, không cần dò lại cả 3 server.
    static string? cachedConnectionString;

    readonly string databaseName;

    public Database(string databaseName = "StudyCafe")
    {
        this.databaseName = databaseName;
    }

    // =====================================================================
    // BƯỚC 1 & BƯỚC 2 DÙNG CHUNG: MỞ KẾT NỐI VÀ TẠO LỆNH CÓ THAM SỐ
    // =====================================================================

    /// <summary>
    /// BƯỚC 1: Tạo và mở một SqlConnection mới tới SQL Server.
    /// Lưu ý: ADO.NET tự dùng Connection Pooling nên mở/đóng kết nối cho từng thao tác rất nhanh và an toàn hơn
    /// việc giữ 1 biến SqlConnection mở suốt vòng đời ứng dụng (nhất là khi nhiều thao tác async chạy song song).
    /// </summary>
    public async Task<SqlConnection> OpenConnectionAsync()
    {
        if (cachedConnectionString != null)
        {
            var known = new SqlConnection(cachedConnectionString);
            await known.OpenAsync();
            return known;
        }

        Exception? firstError = null;
        foreach (var server in Servers)
        {
            var candidate = $"Server={server};Database={databaseName};Integrated Security=true;TrustServerCertificate=true;Connect Timeout=5";
            var connection = new SqlConnection(candidate);
            try
            {
                await connection.OpenAsync();
                cachedConnectionString = candidate;
                return connection;
            }
            catch (SqlException ex)
            {
                await connection.DisposeAsync();
                // Giữ lỗi đầu tiên (.\SQLEXPRESS) vì thường là lỗi sát nhất với máy người dùng
                firstError ??= ex;
            }
        }
        throw firstError!;
    }

    /// <summary>
    /// BƯỚC 2: Tạo SqlCommand và gắn danh sách SqlParameter.
    /// Quy tắc bảo mật: KHÔNG nối chuỗi vào SQL. Mọi giá trị từ người dùng đều đi qua SqlParameter.
    /// Nếu giá trị C# là null thì chuyển thành DBNull.Value để SQL Server hiểu là NULL.
    /// </summary>
    static SqlCommand CreateCommand(
        SqlConnection connection,
        string sql,
        (string Name, object? Value)[] args,
        CommandType commandType = CommandType.Text,
        SqlTransaction? transaction = null)
    {
        var command = new SqlCommand(sql, connection, transaction)
        {
            CommandType = commandType
        };
        foreach (var (name, value) in args)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }

    // =====================================================================
    // CÁC HÀM THỰC THI CHUẨN ADO.NET (TƯƠNG ỨNG LỚP DATABASE TRONG LAB 08)
    // =====================================================================

    /// <summary>
    /// Thực thi câu lệnh SELECT và ánh xạ từng dòng kết quả sang danh sách đối tượng List&lt;T&gt;.
    /// Nhẹ và nhanh hơn SqlDataAdapter + DataSet của Lab 08 vì đọc tuần tự bằng SqlDataReader.
    /// </summary>
    public async Task<List<T>> QueryAsync<T>(string sql, Func<SqlDataReader, T> map, params (string Name, object? Value)[] args)
    {
        // Bước 1: Mở kết nối (await using đảm bảo Bước 4 tự đóng kết nối khi thoát hàm)
        await using var connection = await OpenConnectionAsync();

        // Bước 2: Gắn câu SQL + tham số SqlParameter
        await using var command = CreateCommand(connection, sql, args);

        // Bước 3: Thực thi đọc từng dòng bằng DataReader
        await using var reader = await command.ExecuteReaderAsync();
        var list = new List<T>();
        while (await reader.ReadAsync())
            list.Add(map(reader));

        return list;
        // Bước 4: Tự động đóng reader, command và connection nhờ "await using"
    }

    /// <summary>
    /// Tương đương hàm Execute(string strSQL) trả về DataTable trong Lab 08 (bản async + có SqlParameter).
    /// Dùng khi cần đọc dữ liệu dạng bảng động (DataTable) mà không cần định nghĩa model trước.
    /// </summary>
    public async Task<DataTable> ExecuteDataTableAsync(string sql, params (string Name, object? Value)[] args)
    {
        // Bước 1: Mở kết nối
        await using var connection = await OpenConnectionAsync();

        // Bước 2: Gắn câu SQL + tham số
        await using var command = CreateCommand(connection, sql, args);

        // Bước 3: Thực thi đọc dữ liệu và nạp vào DataTable
        await using var reader = await command.ExecuteReaderAsync();
        var table = new DataTable();
        table.Load(reader);
        return table;
        // Bước 4: Tự động đóng kết nối nhờ "await using"
    }

    /// <summary>
    /// Tương đương hàm ExecuteNonQuery trong Lab 08.
    /// Dùng cho các lệnh INSERT, UPDATE, DELETE không trả về bảng dữ liệu; trả về số dòng bị tác động.
    /// </summary>
    public async Task<int> ExecuteNonQueryAsync(string sql, params (string Name, object? Value)[] args)
    {
        // Bước 1: Mở kết nối
        await using var connection = await OpenConnectionAsync();

        // Bước 2: Gắn câu SQL + tham số
        await using var command = CreateCommand(connection, sql, args);

        // Bước 3: Thực thi lệnh ghi dữ liệu
        return await command.ExecuteNonQueryAsync();
        // Bước 4: Tự động đóng kết nối nhờ "await using"
    }

    /// <summary>
    /// Thực thi truy vấn chỉ lấy đúng 1 ô giá trị đầu tiên (hàng 1, cột 1), ví dụ COUNT(*), SUM(...), SCOPE_IDENTITY().
    /// </summary>
    public async Task<object?> ExecuteScalarAsync(string sql, params (string Name, object? Value)[] args)
    {
        // Bước 1: Mở kết nối
        await using var connection = await OpenConnectionAsync();

        // Bước 2: Gắn câu SQL + tham số
        await using var command = CreateCommand(connection, sql, args);

        // Bước 3: Thực thi lấy 1 giá trị đơn
        return await command.ExecuteScalarAsync();
        // Bước 4: Tự động đóng kết nối nhờ "await using"
    }

    /// <summary>
    /// Gọi Stored Procedure trong SQL Server (như sp_DatCho, sp_HuyDat, sp_CheckIn, sp_capnhatkhongden).
    /// Đặt CommandType = StoredProcedure để SQL Server thực thi trực tiếp thủ tục lưu trữ với tham số chuẩn.
    /// </summary>
    public async Task ExecuteProcAsync(string procedureName, params (string Name, object? Value)[] args)
    {
        // Bước 1: Mở kết nối
        await using var connection = await OpenConnectionAsync();

        // Bước 2: Gắn tên Stored Procedure + tham số
        await using var command = CreateCommand(connection, procedureName, args, CommandType.StoredProcedure);

        // Bước 3: Thực thi thủ tục
        await command.ExecuteNonQueryAsync();
        // Bước 4: Tự động đóng kết nối nhờ "await using"
    }

    // =====================================================================
    // QUẢN LÝ GIAO DỊCH (TRANSACTION: BEGIN / COMMIT / ROLLBACK AN TOÀN)
    // =====================================================================

    /// <summary>
    /// Chạy nhiều câu lệnh SQL trong CÙNG MỘT giao dịch (Transaction).
    /// - Nếu toàn bộ lệnh trong "work" chạy xong không lỗi → tự gọi CommitAsync() để lưu tất cả.
    /// - Nếu bất kỳ lệnh nào ném lỗi → tự gọi RollbackAsync() để hủy sạch mọi thay đổi trước đó (không bị lưu dở dang).
    /// Dùng cho các nghiệp vụ nhiều bước như gọi món (AddToBillAsync: kiểm tra hóa đơn → thêm từng món → cộng lại tổng tiền).
    /// </summary>
    public async Task RunInTransactionAsync(Func<SqlConnection, SqlTransaction, Task> work)
    {
        // Bước 1: Mở kết nối và bắt đầu Transaction
        await using var connection = await OpenConnectionAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

        try
        {
            // Bước 2 & 3: Thực thi chuỗi câu lệnh của lớp nghiệp vụ trên cùng connection + transaction
            await work(connection, transaction);

            // Mọi lệnh đều thành công → chốt lưu toàn bộ vào CSDL
            await transaction.CommitAsync();
        }
        catch
        {
            // Có lỗi ở bất kỳ bước nào → hoàn tác toàn bộ thay đổi trong transaction này.
            // Bọc try/catch quanh RollbackAsync để nếu mất mạng hoặc SQL Server đã tự rollback,
            // lỗi rollback phụ sẽ không đè mất thông báo lỗi gốc của nghiệp vụ.
            if (transaction.Connection != null)
            {
                try
                {
                    await transaction.RollbackAsync();
                }
                catch
                {
                    // Bỏ qua lỗi phụ khi rollback, giữ nguyên ngoại lệ gốc bên dưới
                }
            }
            throw;
        }
        // Bước 4: Tự động đóng transaction và connection nhờ "await using"
    }

    /// <summary>
    /// Hàm phụ dùng bên trong RunInTransactionAsync để chạy 1 lệnh lấy giá trị đơn gắn với transaction hiện tại.
    /// </summary>
    public Task<object?> ExecuteScalarInTranAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        string sql,
        params (string Name, object? Value)[] args)
    {
        return RunScalarAsync();

        async Task<object?> RunScalarAsync()
        {
            await using var command = CreateCommand(connection, sql, args, CommandType.Text, transaction);
            return await command.ExecuteScalarAsync();
        }
    }

    /// <summary>
    /// Hàm phụ dùng bên trong RunInTransactionAsync để chạy 1 lệnh INSERT/UPDATE/DELETE gắn với transaction hiện tại.
    /// </summary>
    public Task<int> ExecuteNonQueryInTranAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        string sql,
        params (string Name, object? Value)[] args)
    {
        return RunNonQueryAsync();

        async Task<int> RunNonQueryAsync()
        {
            await using var command = CreateCommand(connection, sql, args, CommandType.Text, transaction);
            return await command.ExecuteNonQueryAsync();
        }
    }
}
