using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;

namespace CardCleaner.Tests.TestUtilities;

/// <summary>A map pipeline over the two generators a test picks.</summary>
public sealed record TestMapPipeline(IMapGenerator Grid, IMapGenerator Irregular) : IMapPipeline;
