using System.Reflection;
using Core.Domain;

namespace Core.Tests;

/// Тест-«вартовий» архітектури: Core — доменне ядро і не повинне залежати від EF Core.
/// Персистентність живе в Infrastructure, а Core лише описує абстракції (ICatalogStore).
public class ArchitectureTests
{
    private const string ForbiddenPrefix = "Microsoft.EntityFrameworkCore";

    private static readonly Assembly CoreAssembly = typeof(Product).Assembly;

    [Fact]
    public void CoreAssembly_DoesNotReferenceEntityFramework()
    {
        // Компілятор вносить у метадані лише ті збірки, типи яких реально використано,
        // тож посилання з'явиться, щойно в Core потрапить будь-який тип EF.
        var efReferences = CoreAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .Where(name => name.StartsWith(ForbiddenPrefix, StringComparison.Ordinal))
            .ToList();

        Assert.True(efReferences.Count == 0,
            $"Core не повинен залежати від EF Core, але посилається на: {string.Join(", ", efReferences)}");
    }

    [Fact]
    public void CoreTypes_DoNotExposeEntityFrameworkTypes()
    {
        // Друга лінія захисту: жоден тип Core не успадковує EF-тип і не використовує його
        // в полях, властивостях чи сигнатурах методів.
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic |
                                 BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        var violations = new List<string>();
        foreach (var type in CoreAssembly.GetTypes())
        {
            var used = new List<Type>();
            if (type.BaseType is not null) used.Add(type.BaseType);
            used.AddRange(type.GetInterfaces());
            used.AddRange(type.GetFields(all).Select(f => f.FieldType));
            used.AddRange(type.GetProperties(all).Select(p => p.PropertyType));
            foreach (var method in type.GetMethods(all))
            {
                used.Add(method.ReturnType);
                used.AddRange(method.GetParameters().Select(p => p.ParameterType));
            }
            used.AddRange(type.GetConstructors(all).SelectMany(c => c.GetParameters()).Select(p => p.ParameterType));

            violations.AddRange(used
                .SelectMany(Flatten)
                .Where(IsFromEntityFramework)
                .Select(t => $"{type.FullName} -> {t.FullName}"));
        }

        Assert.True(violations.Count == 0,
            $"Типи Core використовують EF Core:{Environment.NewLine}{string.Join(Environment.NewLine, violations.Distinct())}");
    }

    // Розгортає масиви, by-ref та узагальнені аргументи: List<DbSet<T>> теж має бути виявлено.
    private static IEnumerable<Type> Flatten(Type type)
    {
        if (type.HasElementType && type.GetElementType() is { } element)
            return Flatten(element);
        if (type.IsGenericType)
            return type.GetGenericArguments().SelectMany(Flatten).Prepend(type.GetGenericTypeDefinition());
        return [type];
    }

    private static bool IsFromEntityFramework(Type type) =>
        !type.IsGenericParameter &&
        (type.Assembly.GetName().Name ?? string.Empty).StartsWith(ForbiddenPrefix, StringComparison.Ordinal);
}
