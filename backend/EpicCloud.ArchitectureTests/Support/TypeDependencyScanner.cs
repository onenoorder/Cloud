using System.Reflection;

namespace EpicCloud.ArchitectureTests.Support;

/// <summary>Collects every type that appears in a declaration (base types, interfaces, fields, properties, methods, constructors) of an assembly.</summary>
public static class TypeDependencyScanner
{
    private const BindingFlags AllDeclared =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    public static HashSet<Type> DeclaredDependenciesOf(Assembly assembly) =>
        assembly.GetTypes().SelectMany(DependenciesOf).SelectMany(Expand).ToHashSet();

    private static IEnumerable<Type> DependenciesOf(Type type) =>
        InheritanceOf(type).Concat(FieldsAndProperties(type)).Concat(Methods(type)).Concat(Constructors(type));

    private static IEnumerable<Type> InheritanceOf(Type type) =>
        type.GetInterfaces().Concat(type.BaseType is null ? [] : [type.BaseType]);

    private static IEnumerable<Type> FieldsAndProperties(Type type) =>
        type.GetFields(AllDeclared).Select(field => field.FieldType)
            .Concat(type.GetProperties(AllDeclared).Select(property => property.PropertyType));

    private static IEnumerable<Type> Methods(Type type) =>
        type.GetMethods(AllDeclared).SelectMany(method => ParameterTypes(method).Append(method.ReturnType));

    private static IEnumerable<Type> Constructors(Type type) =>
        type.GetConstructors(AllDeclared).SelectMany(ParameterTypes);

    private static IEnumerable<Type> ParameterTypes(MethodBase method) =>
        method.GetParameters().Select(parameter => parameter.ParameterType);

    private static IEnumerable<Type> Expand(Type type) =>
        type.HasElementType ? Expand(type.GetElementType()!) : type.IsGenericType ? ExpandGeneric(type) : [type];

    private static IEnumerable<Type> ExpandGeneric(Type type) =>
        type.GetGenericArguments().SelectMany(Expand).Append(type.GetGenericTypeDefinition());
}
