using System;

namespace WindowsFormsApp1.Domain
{
    public class OperationResult
    {
        protected OperationResult(bool isSuccess, string errorMessage)
        {
            IsSuccess = isSuccess;
            ErrorMessage = errorMessage;
        }

        public bool IsSuccess { get; }

        public string ErrorMessage { get; }

        public static OperationResult Success()
        {
            return new OperationResult(true, null);
        }

        public static OperationResult Fail(string errorMessage)
        {
            return new OperationResult(false, errorMessage);
        }
    }

    public sealed class OperationResult<T> : OperationResult
    {
        private OperationResult(bool isSuccess, T value, string errorMessage)
            : base(isSuccess, errorMessage)
        {
            Value = value;
        }

        public T Value { get; }

        public static OperationResult<T> Success(T value)
        {
            return new OperationResult<T>(true, value, null);
        }

        public new static OperationResult<T> Fail(string errorMessage)
        {
            return new OperationResult<T>(false, default(T), errorMessage);
        }
    }
}
