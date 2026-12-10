using System.ComponentModel.DataAnnotations;

namespace SetlistMaker.Api.Services;

public static class ValidationHelper
{
    public static Dictionary<string, string[]> ValidateObject(object instance)
    {
        var context = new ValidationContext(instance);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, context, results, validateAllProperties: true);

        return results
            .SelectMany(r => (r.MemberNames.Any() ? r.MemberNames : new[] { string.Empty })
                .Select(member => (member, message: r.ErrorMessage ?? "入力値が不正です．")))
            .GroupBy(x => x.member)
            .ToDictionary(g => g.Key, g => g.Select(x => x.message).ToArray());
    }
}
