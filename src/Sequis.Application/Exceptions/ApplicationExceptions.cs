namespace Sequis.Application.Exceptions;

public sealed class DuplicateApplicationNumberException()
    : Exception("An application with that application number already exists.");
