using System;

namespace managementSystem.Services
{
    // Represents a business-level exception that should be shown to the user
    public class BusinessException : Exception
    {
        public BusinessException()
        {
        }

        public BusinessException(string message) : base(message)
        {
        }

        public BusinessException(string message, Exception inner) : base(message, inner)
        {
        }
    }
}
