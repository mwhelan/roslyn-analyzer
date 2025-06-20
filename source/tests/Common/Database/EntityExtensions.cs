using System.Reflection;
using Newtonsoft.Json;
using RoslynAnalyzer.SharedKernel;
using TestStack.Dossier;
using TestStack.Dossier.Lists;

namespace Tests.Common.RoslynAnalyzer.Database;

public static class EntityExtensions
{
    private static IDb _db;

    public static IDb Db
    {
        get
        {
            if (_db == null)
            {
                throw new InvalidOperationException("The Db needs to be configured at startup");
            }
            return _db;
        }
        set => _db = value;
    }

    public static TEntity WithEntityId<TEntity>(this TEntity entity, Guid id)
        where TEntity : Entity
    {
        entity.Id = id;
        return entity;
    }

    public static TObject Persist<TObject, TBuilder>(this TestDataBuilder<TObject, TBuilder> entity)
        where TObject : Entity
        where TBuilder : TestDataBuilder<TObject, TBuilder>, new()
    {
        var obj = entity.Build();
        if (obj.Id == Guid.Empty)
        {
            obj.Id = Guid.NewGuid();
        }
        Db.Insert<TObject>(obj);
        return obj;
    }

    public static List<TObject> Persist<TObject, TBuilder>(this ListBuilder<TObject, TBuilder> entityList)
        where TObject : Entity
        where TBuilder : TestDataBuilder<TObject, TBuilder>, new()
    {
        var list = entityList
            .All()
            .Set(x => x.Id, Guid.NewGuid())
            .BuildList()
            .ToArray();
        Db.Insert<TObject>(list);
        return list.ToList();
    }

    public static T Persist<T>(this Entity entity) where T : Entity
    {
        Db.Insert<T>(entity);
        return entity as T;
    }

    public static int Persist<T>(this IEnumerable<Entity> entities) where T : Entity
    {
        return Db.Insert<T>(entities.ToArray());
    }

    public static T Update<T>(this Entity entity) where T : Entity
    {
        Db.Update<T>(entity);
        return entity as T;
    }


    public static string ToJson<TObject, TBuilder>(this TestDataBuilder<TObject, TBuilder> entity)
        where TObject : class
        where TBuilder : TestDataBuilder<TObject, TBuilder>, new()
    {
        var obj = entity.Build();
        return obj.ToJson();
    }

    public static string ToJson(this object entity)
    {
        var settings = new JsonSerializerSettings { ReferenceLoopHandling = ReferenceLoopHandling.Ignore };
        return JsonConvert.SerializeObject(entity, Formatting.Indented, settings);
    }

    public static void SetValue(this object target, string propertyName, object propertyValue)
    {
        PropertyInfo? property = target.GetType()
            .GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        if (property?.CanWrite == true)
        {
            property.SetValue(target, propertyValue, null);
        }
    }
}
