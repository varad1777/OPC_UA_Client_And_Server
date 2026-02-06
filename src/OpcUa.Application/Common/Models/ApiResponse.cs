namespace OpcUa.Application.Common.Models
{
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;

        // FIX: Data can be null
        public T? Data { get; set; }
    }
}
