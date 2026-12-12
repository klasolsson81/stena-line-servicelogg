using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Servicelogg.Api.Dtos;

// The query string's counterpart of EnumNameConverter: exactly one of the enum's names, and nothing else. The
// default binder also reads a number ("99") and a list ("Cabin,Cleaning", which becomes the flags 0 | 2) and
// answers with a value that was never asked for.
public class EnumNameBinder<T> : IModelBinder
    where T : struct, Enum
{
    // The names that the value may be. All of them unless a subclass leaves some out.
    protected virtual IReadOnlyList<T> Allowed { get; } = Enum.GetValues<T>();

    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var values = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (values.Length == 0 || string.IsNullOrEmpty(values.FirstValue))
        {
            return Task.CompletedTask;
        }

        var names = Allowed.Select(value => value.ToString()).ToList();
        if (values.Length == 1 && names.Contains(values.FirstValue, StringComparer.Ordinal))
        {
            bindingContext.Result = ModelBindingResult.Success(Enum.Parse<T>(values.FirstValue));
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(
                bindingContext.ModelName, $"The value must be one of: {string.Join(", ", names)}.");
        }

        return Task.CompletedTask;
    }
}
