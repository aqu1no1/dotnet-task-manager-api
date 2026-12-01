namespace TaskManager.Api.Common.Errors;

public class BusinessRuleException(string message) : Exception(message);
