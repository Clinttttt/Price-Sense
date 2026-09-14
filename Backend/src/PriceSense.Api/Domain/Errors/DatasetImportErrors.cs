using PriceSense.Api.Domain.Common;

namespace PriceSense.Api.Domain.Errors;

public static class DatasetImportErrors
{
    public static Error NotFound(Guid importId) =>
        Error.NotFound("import.not_found", $"Import {importId} was not found.");

    public static readonly Error FileMissing =
        Error.Validation("import.file_missing", "No file was supplied.");

    public static Error FileTooLarge(long maxBytes) =>
        Error.Validation(
            "import.file_too_large",
            $"The file exceeds the maximum upload size of {maxBytes / (1024 * 1024)} MB.");

    public static Error UnsupportedExtension(string extension) =>
        Error.Validation(
            "import.unsupported_extension",
            $"'{extension}' is not supported. Upload a .csv file.");

    public static Error MissingColumns(IEnumerable<string> columns) =>
        Error.Validation(
            "import.missing_columns",
            $"The file is missing required column(s): {string.Join(", ", columns)}.");

    public static readonly Error NoDataRows =
        Error.Validation("import.no_data_rows", "The file contains a header but no data rows.");

    public static Error AlreadyImported(string checksum, Guid existingImportId) =>
        Error.Conflict(
            "import.already_imported",
            $"A file with checksum {checksum[..12]}… was already imported as {existingImportId}. " +
            "Use overwrite mode if the file has been revised.");
}

public static class UserErrors
{
    public static readonly Error InvalidCredentials =
        // Deliberately identical for an unknown email and a wrong password: distinguishing them
        // tells an attacker which accounts exist.
        Error.Unauthorized("user.invalid_credentials", "The email or password is incorrect.");

    public static Error NotFound(Guid userId) =>
        Error.NotFound("user.not_found", $"User {userId} was not found.");

    public static Error DuplicateEmail(string email) =>
        Error.Conflict("user.duplicate_email", $"An account already exists for {email}.");
}
