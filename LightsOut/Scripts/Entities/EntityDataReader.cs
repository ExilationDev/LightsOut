using System.Text.Json;
using Microsoft.Xna.Framework.Content;

namespace LightsOut.Scripts.Entities;

public class EntityDataReader : ContentTypeReader<EntityData>
{
    protected override EntityData Read(ContentReader input, EntityData existingInstance)
    {
        string json = input.ReadString();
        return JsonSerializer.Deserialize<EntityData>(
            json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
        );
    }
}
