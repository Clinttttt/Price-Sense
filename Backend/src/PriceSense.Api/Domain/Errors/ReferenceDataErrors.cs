using PriceSense.Api.Domain.Common;

namespace PriceSense.Api.Domain.Errors;

public static class CommodityErrors
{
    public static Error NotFound(int commodityId) =>
        Error.NotFound("commodity.not_found", $"Commodity {commodityId} was not found.");

    public static Error CodeNotFound(string code) =>
        Error.NotFound("commodity.code_not_found", $"No commodity matches the code '{code}'.");

    public static Error DuplicateCode(string code) =>
        Error.Conflict("commodity.duplicate_code", $"The commodity code '{code}' is already in use.");

    public static Error UnitMismatch(string expected, string actual) =>
        Error.Validation(
            "commodity.unit_mismatch",
            $"Expected the unit '{expected}' for this commodity but the row supplied '{actual}'.");
}

public static class MunicipalityErrors
{
    public static Error NotFound(int municipalityId) =>
        Error.NotFound("municipality.not_found", $"Municipality {municipalityId} was not found.");

    public static Error CodeNotFound(string code) =>
        Error.NotFound(
            "municipality.code_not_found",
            $"'{code}' is not one of the five CARCANMADCARLAN municipalities.");
}
