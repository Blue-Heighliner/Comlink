namespace BlueHeighliner.Comlink;

/// <summary>Finds the properties a selector names and makes their delegates.</summary>
internal static class BinaryProperties
{
    /// <summary>The property a selector such as <c>x => x.Id</c> names.</summary>
    public static PropertyInfo Select<T, TValue>(Expression<Func<T, TValue>> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        Expression body = selector.Body;
        while (body is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked or ExpressionType.TypeAs } conversion)
        {
            body = conversion.Operand;
        }

        return body is MemberExpression { Member: PropertyInfo property } member && member.Expression == selector.Parameters[0]
            ? property
            : throw new InvalidOperationException($"{selector} does not select a property of {typeof(T).Name}.");
    }

    /// <summary>Whether a property is declared as able to be null. A reference type property declared as a type parameter says nothing either way at run time, so it is taken not to be.</summary>
    public static bool IsNullable(PropertyInfo property)
    {
        if (property.PropertyType.IsValueType)
        {
            return Nullable.GetUnderlyingType(property.PropertyType) is not null;
        }

        Type declaring = property.DeclaringType!;
        bool parameter = declaring.IsGenericType && declaring.GetGenericTypeDefinition().GetProperty(property.Name)?.PropertyType.IsGenericParameter is true;
        return !parameter && new NullabilityInfoContext().Create(property).ReadState is NullabilityState.Nullable;
    }

    /// <summary>The delegates of a property whose type is the field's, its nullable form, or what the nullable form of the field's is of.</summary>
    public static BinaryProperty<T, TWire> Create<T, TWire>(PropertyInfo property)
    {
        Type type = property.PropertyType;
        Type wire = typeof(TWire);
        if (property.GetMethod is null || property.SetMethod is null)
        {
            throw new InvalidOperationException($"{property.Name} needs a getter and a setter.");
        }

        if (type == wire)
        {
            return new()
            {
                Name = property.Name,
                Get = property.GetMethod.CreateDelegate<Func<T, TWire>>(),
                Set = property.SetMethod.CreateDelegate<Action<T, TWire>>()
            };
        }

        string method = Nullable.GetUnderlyingType(type) == wire ? nameof(FromNullable) : Nullable.GetUnderlyingType(wire) == type ? nameof(ToNullable) : string.Empty;
        if (method.Length is 0)
        {
            throw new InvalidOperationException($"{property.Name} is a {type.Name}, which this field does not lay out.");
        }

        Type value = Nullable.GetUnderlyingType(type) ?? type;
        return (BinaryProperty<T, TWire>)typeof(BinaryProperties).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static)!.MakeGenericMethod(typeof(T), value).Invoke(null, [property])!;
    }

    /// <summary>The delegates of a list property, which is a list or an array.</summary>
    public static BinaryProperty<T, IReadOnlyList<TItem>> CreateList<T, TItem>(PropertyInfo property)
    {
        Type type = property.PropertyType;
        if (property.GetMethod is null || property.SetMethod is null)
        {
            throw new InvalidOperationException($"{property.Name} needs a getter and a setter.");
        }

        bool array = type == typeof(TItem[]);
        if (!array && !type.IsAssignableFrom(typeof(List<TItem>)))
        {
            throw new InvalidOperationException($"{property.Name} is a {type.Name}; a list property is an array or something a List<{typeof(TItem).Name}> can be set to.");
        }

        Action<T, object> set = (Action<T, object>)typeof(BinaryProperties).GetMethod(nameof(Setter), BindingFlags.NonPublic | BindingFlags.Static)!.MakeGenericMethod(typeof(T), type).Invoke(null, [property])!;
        return new()
        {
            Name = property.Name,
            Get = property.GetMethod.CreateDelegate<Func<T, IReadOnlyList<TItem>>>(),
            Set = array ? (target, list) => set(target, list.ToArray()) : (target, list) => set(target, list)
        };
    }

    private static Action<T, object> Setter<T, TProperty>(PropertyInfo property)
    {
        Action<T, TProperty> set = property.SetMethod!.CreateDelegate<Action<T, TProperty>>();
        return (target, value) => set(target, (TProperty)value);
    }

    private static BinaryProperty<T, TValue> FromNullable<T, TValue>(PropertyInfo property)
        where TValue : struct
    {
        Func<T, TValue?> get = property.GetMethod!.CreateDelegate<Func<T, TValue?>>();
        Action<T, TValue?> set = property.SetMethod!.CreateDelegate<Action<T, TValue?>>();
        return new()
        {
            Name = property.Name,
            CanRefuse = true,
            Get = target => get(target) ?? throw new ArgumentException("A value is required."),
            Set = (target, value) => set(target, value)
        };
    }

    private static BinaryProperty<T, TValue?> ToNullable<T, TValue>(PropertyInfo property)
        where TValue : struct
    {
        Func<T, TValue> get = property.GetMethod!.CreateDelegate<Func<T, TValue>>();
        Action<T, TValue> set = property.SetMethod!.CreateDelegate<Action<T, TValue>>();
        return new()
        {
            Name = property.Name,
            Get = target => get(target),
            Set = (target, value) => set(target, value ?? throw new InvalidDataException("The field is empty but the property needs a value."))
        };
    }
}
