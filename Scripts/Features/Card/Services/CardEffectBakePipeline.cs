using System;
using System.Threading.Tasks;
using Godot;
using CardCleaner.Scripts.Features.Card.Models.EffectBaking;

namespace CardCleaner.Scripts.Features.Card.Services;

/// <summary>
///     The pipeline behind <see cref="CardEffectNormalMapCache" />. Once a frame, on the main thread, it asks its
///     <see cref="IBakeScheduler{TArt,TMap}" /> to hand out the finished maps and read back the next few art textures;
///     the pure bake runs on the .NET thread pool.
/// </summary>
internal sealed class CardEffectBakePipeline
{
    private readonly IBakeScheduler<Texture2D, ImageTexture> _scheduler;
    private readonly Action _pump;
    private SceneTree? _pumpingOn;

    public CardEffectBakePipeline()
    {
        _pump = Pump;
        _scheduler = BakeSchedulers.Create<Texture2D, ImageTexture>(StartBake, ToTexture, ReportFailure);
    }

    public void Request(Texture2D art, Action<ImageTexture> onReady)
    {
        if (_scheduler.Request(art, onReady))
            StartPumping();
    }

    /// <summary>Stops handing out maps; the bakes in flight finish on their own and are dropped.</summary>
    public void Stop()
    {
        _scheduler.Cancel();
        if (_pumpingOn == null) return;

        _pumpingOn.ProcessFrame -= _pump;
        _pumpingOn = null;
    }

    private void StartPumping()
    {
        if (_pumpingOn != null || Engine.GetMainLoop() is not SceneTree tree) return;

        _pumpingOn = tree;
        tree.ProcessFrame += _pump;
    }

    private void Pump()
    {
        if (!_scheduler.Pump())
            Stop();
    }

    private static Task<CardEffectNormalMap>? StartBake(Texture2D art)
    {
        var image = art.GetImage();
        if (image == null)
        {
            GD.PushError($"Art texture {art.ResourcePath} has no image; its card shows no rarity effect.");
            return null;
        }

        if (image.IsCompressed())
            image.Decompress();

        // GetData holds every mip level of an imported texture; the baker wants the base level only.
        image.ClearMipmaps();
        image.Convert(Image.Format.Rgba8);
        // The worker gets plain bytes only; every Godot object stays on the main thread.
        var rgba = image.GetData();
        var width = image.GetWidth();
        var height = image.GetHeight();
        return Task.Run(() => CardEffectNormalBaker.Bake(rgba, width, height));
    }

    private static ImageTexture ToTexture(CardEffectNormalMap map)
    {
        return ImageTexture.CreateFromImage(
            Image.CreateFromData(map.Width, map.Height, false, Image.Format.Rgba8, map.Rgba));
    }

    private static void ReportFailure(Texture2D art, Exception? error)
    {
        GD.PushError($"Baking the bevel map of {art.ResourcePath} failed: {error}");
    }
}
