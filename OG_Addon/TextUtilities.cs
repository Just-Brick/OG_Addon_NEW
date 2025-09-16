using System.Collections.Generic;
using Il2CppKernys.Bson;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;

namespace OG_Addon
{
    public static class TextUtilities
    {
        public static readonly List<string> randomPlayerLeftTextForUnknownReasons = new List<string>
        {
            "{0} was disintegrated into pixels",
            "{0} was moved to another layer",
            "{0} was thrown off the canvas",
            "{0} flowed out in the darkness",
            "{0} vanished into thin air",
            "{0} was swept away by the void",
            "{0} dissolved into the ether.",
            "{0} slipped through the cracks of reality",
            "{0} was erased from existence",
            "{0} faded into the shadows",
            "{0} was pulled into a parallel dimension",
            "{0} disbanded into fragments",
            "{0} was consumed by the abyss",
            "{0} was whisked away by a glitch",
            "{0} was absorbed by the program",
        };

        public static BSONObject ToBson(string json)
        {
            BsonDocument bsonDocument = BsonSerializer.Deserialize<BsonDocument>(json);
            var bytes = bsonDocument.ToBson();
            return SimpleBSON.Load(bsonDocument.ToBson());
        }
    }
}
