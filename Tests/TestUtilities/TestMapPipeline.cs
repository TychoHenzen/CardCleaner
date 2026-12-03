using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;

namespace CardCleaner.Tests.TestUtilities;

/// <summary>A map pipeline a test builds from the two generators it wants the cabinet to hand out.</summary>
public sealed record TestMapPipeline(IMapGenerator Grid, IMapGenerator Irregular) : IMapPipeline;
