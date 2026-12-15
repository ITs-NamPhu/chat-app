namespace ChatApp.Application.Common
{
    public class ApiResponse<T>
    {
        public int Ec { get; set; } = 0; // 0: Thành công, Khác 0: Lỗi
        public string Em { get; set; } = "Success";
        public T? Dt { get; set; }
        public object? Meta { get; set; } // Dùng cho phân trang (Pagination)

        // Helper trả về thành công nhanh
        public static ApiResponse<T> Success(T data, string message = "Success", object? meta = null)
        {
            return new ApiResponse<T> { Ec = 0, Em = message, Dt = data, Meta = meta };
        }

        // Helper trả về lỗi nhanh
        public static ApiResponse<T> Fail(int errorCode, string errorMessage)
        {
            return new ApiResponse<T> { Ec = errorCode, Em = errorMessage, Dt = default };
        }
    }
}