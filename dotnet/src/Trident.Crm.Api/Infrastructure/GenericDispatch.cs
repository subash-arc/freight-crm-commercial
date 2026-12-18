using System.Reflection;
using System.Text.Json;

namespace Trident.Crm.Api.Infrastructure;

/// <summary>Calls a generic service method for an entity type known only at runtime.</summary>
public static class GenericDispatch
{
    public static async Task<object?> InvokeAsync(object target, string method, Type typeArg, params object?[] args)
    {
        var mi = target.GetType().GetMethod(method, BindingFlags.Public | BindingFlags.Instance)!.MakeGenericMethod(typeArg);
        var task = (Task)mi.Invoke(target, args)!;
        await task;
        return task.GetType().GetProperty("Result")?.GetValue(task);
    }

    public static object Deserialize(JsonElement body, Type type, JsonSerializerOptions options) =>
        body.Deserialize(type, options) ?? throw new ArgumentException("The request body is empty.");
}
