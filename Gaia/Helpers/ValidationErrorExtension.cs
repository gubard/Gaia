using System.ComponentModel.DataAnnotations;
using Gaia.Models;

namespace Gaia.Helpers;

public static class ValidationErrorExtension
{
    public static Result ToResult(this List<ValidationError> errors)
    {
        if (errors.Count == 0)
        {
            return Result.Ok;
        }

        if (errors.Count == 1)
        {
            return errors[0];
        }

        return new ValidationErrors(errors.ToArray());
    }

    public static Result ToResult(this ValidationError[] errors)
    {
        if (errors.Length == 0)
        {
            return Result.Ok;
        }

        if (errors.Length == 1)
        {
            return errors[0];
        }

        return new ValidationErrors(errors.ToArray());
    }
}
