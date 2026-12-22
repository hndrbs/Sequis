namespace Sequis.Application.Exceptions;

public sealed class DuplicateApplicationNumberException()
    : Exception("An application with that application number already exists.");

public sealed class ApplicationNotFoundException()
    : Exception("Application was not found.");

public sealed class ApplicationImageNotFoundException()
    : Exception("Application image was not found.");

public sealed class UnsupportedImageFormatException(
    string message = "Unsupported image file. Only JPG, JPEG, and PNG are supported.")
    : Exception(message);

public sealed class ImageTooLargeException()
    : Exception("Image file size must not exceed 5 MB.");
