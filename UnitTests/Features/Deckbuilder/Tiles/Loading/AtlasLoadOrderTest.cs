using System;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;

namespace CardCleaner.Tests.Features.Deckbuilder.Tiles.Loading;

/// <summary>
/// The compiled atlas loader tries a cached build, then the mapping, then the atlas texture from the engine resource
/// and then from the file, and caches only a build that succeeded.
/// </summary>
[TestSuite]
public class AtlasLoadOrderTest
{
    private static readonly AtlasMapping.AtlasMappingData Mapping = new()
    {
        Atlas = new AtlasMapping.AtlasInfo { Path = "res://atlas.png" }
    };

    private sealed class Run
    {
        public readonly MappingTileSetCache<string> Cache = new("res://default.json");
        public AtlasMapping.AtlasMappingData? MappingToReturn = Mapping;
        public string? ResourceTexture;
        public string? FileTexture;
        public bool BuildThrows;
        public int Mappings, Resources, Files, Builds, Stores;

        public string? Load(string? path = null) => AtlasLoadOrder.Load(
            path,
            new AtlasLookups<string, string>
            {
                FindCached = Cache.Find,
                Store = (mappingPath, tiles) =>
                {
                    Stores++;
                    Cache.Store(mappingPath, tiles);
                },
                LoadMapping = _ => { Mappings++; return MappingToReturn; },
                LoadResource = _ => { Resources++; return ResourceTexture; },
                LoadFile = _ => { Files++; return FileTexture; }
            },
            (_, texture) =>
            {
                Builds++;
                return BuildThrows ? throw new InvalidOperationException("no") : "tiles from " + texture;
            });
    }

    [TestCase]
    public static void ACachedBuildIsReturnedWithoutReadingAnything()
    {
        var run = new Run();
        run.Cache.Store(null, "cached");

        AssertThat(run.Load()).IsEqual("cached");
        AssertThat(run.Mappings + run.Resources + run.Files + run.Builds).IsEqual(0);
    }

    [TestCase]
    public static void AMissingMappingOrAtlasLoadsNoTextureAndCachesNothing()
    {
        var run = new Run { MappingToReturn = null, ResourceTexture = "res" };
        AssertThat(run.Load()).IsNull();

        run.MappingToReturn = new AtlasMapping.AtlasMappingData();
        AssertThat(run.Load()).IsNull();

        AssertThat(run.Resources + run.Files + run.Builds).IsEqual(0);
        AssertThat(run.Cache.Find(null)).IsNull();
    }

    [TestCase]
    public static void TheEngineResourceWinsOverTheFile()
    {
        var run = new Run { ResourceTexture = "res", FileTexture = "file" };

        AssertThat(run.Load()).IsEqual("tiles from res");
        AssertThat(run.Files).IsEqual(0);
    }

    [TestCase]
    public static void TheFileIsReadOnlyWhenTheResourceIsMissing()
    {
        var run = new Run { FileTexture = "file" };

        AssertThat(run.Load()).IsEqual("tiles from file");
        AssertThat(run.Files).IsEqual(1);
    }

    [TestCase]
    public static void NoTextureMeansNoBuildAndNothingCached()
    {
        var run = new Run();

        AssertThat(run.Load()).IsNull();
        AssertThat(run.Builds).IsEqual(0);
        AssertThat(run.Cache.Find(null)).IsNull();
    }

    [TestCase]
    public static void ABuildIsCachedUnderItsMappingAndLoadedOnce()
    {
        var run = new Run { ResourceTexture = "res" };

        AssertThat(run.Load("user://test.json")).IsEqual("tiles from res");
        AssertThat(run.Load("user://test.json")).IsEqual("tiles from res");

        AssertThat(run.Builds).IsEqual(1);
        AssertThat(run.Stores).IsEqual(1);
        AssertThat(run.Cache.Find(null)).IsNull();
    }

    [TestCase]
    public static void ABuildThatThrowsReturnsNullAndCachesNothing()
    {
        var run = new Run { ResourceTexture = "res", BuildThrows = true };

        AssertThat(run.Load()).IsNull();
        AssertThat(run.Cache.Find(null)).IsNull();
        AssertThat(run.Stores).IsEqual(0);
    }
}
