using OledSentinel.Core.Animation.Effects;

namespace OledSentinel.Core.Animation;

/// <param name="Id">Stable identifier stored in settings; never rename.</param>
public sealed record EffectDescriptor(string Id, string Name, string Description, Func<Effect> Create);

/// <summary>Every available effect. Adding one means writing the class and adding a line here.</summary>
public static class EffectCatalog
{
    public static IReadOnlyList<EffectDescriptor> All { get; } =
    [
        new("bioluminescence", "Bioluminescence", "Translucent jellyfish pulse through dark water.", () => new Bioluminescence()),
        new("fireflies", "Fireflies", "Lone lights wander and glow in their own time.", () => new Fireflies()),
        new("synapse", "Synapse", "Branching networks grow, fire and fade.", () => new Synapse()),
        new("helix", "Helix", "A rotating double helix drifts past.", () => new Helix()),
        new("prism", "Prism", "Spectral wireframe crystals turn in space.", () => new Prism()),
        new("lissajous", "Lissajous", "Harmonic curves slowly change their ratios.", () => new Lissajous()),
        new("fibonacci", "Fibonacci", "Golden-angle seeds bloom, dissolve and reform.", () => new Fibonacci()),
        new("tesseract", "Tesseract", "A four-dimensional cube rotates through itself.", () => new Tesseract()),
        new("comet", "Comet", "A bright nucleus roams with a dissolving tail.", () => new Comet()),
        new("starfield", "Starfield", "A slow drift through sparse stars.", () => new Starfield()),
        new("orbital", "Orbital", "A tiny planetary system traces its orbits.", () => new Orbital()),
        new("supernova", "Supernova", "Dust gathers, ignites and gently scatters.", () => new Supernova()),
        new("aurora", "Aurora", "Slender ribbons of light fold and shimmer.", () => new Aurora()),
        new("vortex", "Vortex", "Streamlines follow a changing flow field.", () => new Vortex()),
        new("chaos", "Chaos", "Double pendulums never swing the same way twice.", () => new Chaos()),
        new("ripples", "Ripples", "Expanding rings meet and interfere.", () => new Ripples()),
        new("digital-rain", "Digital Rain", "Invented glyphs fall in fading columns.", () => new DigitalRain()),
        new("retro", "Retro", "Neon polygons bounce with soft echoes.", () => new Retro()),
        new("life", "Life", "Conway's cells evolve in drifting colonies.", () => new Life()),
        new("strange-attractor", "Strange Attractor", "The Lorenz system draws its butterfly.", () => new StrangeAttractor()),
    ];

    public static EffectDescriptor? Find(string id) => All.FirstOrDefault(e => e.Id == id);
}
