# Animations

All effects are computed in real time from a random seed. There are no images, videos, fonts or downloads.

## Contract

Checked for every effect by the core test suite:

- **Sparse.** Under 3% of pixels above a faint threshold (6% of full brightness) and mean brightness under 0.6% of white, in forty samples over 80 seconds. The artistic target is about 1% lit.
- **Moving.** No pixel lit in more than 30% of those samples.
- **Gradual.** No jump in overall brightness between frames.
- **Bounded.** At most 3072 primitives per frame; no growth over ten simulated minutes; no NaN or infinity on 4K, ultrawide, portrait, tiny or resized screens.
- **Independent of frame rate.** Long frames are split into steps of at most 1/60 s; anything over 0.1 s is discarded instead of caught up.
- **Reproducible.** The same seed gives the same frames.

These are design limits, not a burn-in guarantee. The Brightness setting (80% by default) and the dimming stage scale every effect further.

`U` is a thousandth of the shorter screen edge, so sizes and speeds look alike on every resolution. Object counts follow the aspect ratio.

## The effects

| Effect | How it works |
|---|---|
| Bioluminescence | Jellyfish bells are surfaces of revolution seen at a tilt. A fast closing stroke produces thrust; tentacles are chains of fixed-length links moved by a travelling wave. |
| Fireflies | Each fly steers and flashes on its own schedule: quick rise, exponential decay, then darkness. |
| Synapse | Tips grow and branch at random. Impulses follow the route from the cell body to a terminal. Old branches fade, and whole networks drift and are replaced. |
| Helix | Two strands around a bending axis with depth shading. Rungs appear and disappear along it. |
| Prism | Tetrahedra, octahedra and icosahedra under quaternion rotation and perspective. A spectrum moves along the edges, with faint red and violet fringes. Crystals avoid each other. |
| Lissajous | Three pens with harmonic motion whose frequency ratio glides between simple intervals such as 3:2 and 5:4. |
| Fibonacci | 233 seeds at multiples of the golden angle bloom, ripple, scatter and reform elsewhere. |
| Tesseract | 16 vertices and 32 edges rotated in four planes, then projected 4D → 3D → 2D. |
| Comet | A wandering nucleus sheds particles that cool from white to violet. |
| Starfield | Perspective star field with a drifting vanishing point. Stars fade in at the far plane. |
| Orbital | Planets on exact Keplerian ellipses (Kepler's equation, third-law periods), so orbits cannot decay. |
| Supernova | Dust spirals in, a star swells, and shells expand with drag. The peak is reached gradually. |
| Aurora | Three folding ribbons made of thin vertical rays. |
| Vortex | Tracers follow drifting eddies whose speed is zero at the core, so light never collects there. |
| Chaos | Double pendulums integrated with fourth-order Runge–Kutta. A test checks energy conservation. |
| Ripples | Damped wave rings. Bright nodes mark the computed intersections of rings from different drops. |
| Digital Rain | Columns of invented glyphs drawn as strokes on a 3×4 lattice. |
| Retro | A triangle and a quadrilateral whose corners bounce off the screen edges, with fading echoes. |
| Life | Conway's rules (B3/S23) in drifting colonies. Long-lived cells dim; repeating colonies fade and are reseeded. |
| Strange Attractor | Three nearby points on the Lorenz system (σ=10, ρ=28, β=8/3), drawn as 3D trails from a turning viewpoint. |

### Cats

The ten cats share one body, in `Animation/Feline`. A posture is a set of joint positions in 3D; the legs are solved so that the paws reach their targets. The limbs are merged into one shape and only its outline is drawn, so a cat can turn, sit or curl up without lines crossing inside it. Eyes blink, ears twitch, and the tail follows with a delay.

| Effect | How it works |
|---|---|
| Caramel Wanderer | A four-beat walk driven by distance: planted paws stay where they are while the body moves on. It stops, looks at a faint light, turns and strolls on. |
| Dreaming Kitten | Breathing widens the flanks. Slow transitions between curled and dozing postures, twitches, and motes that rise and fade. |
| Biscuit Maker | Paws press alternately, never both in the air. Each press starts a short-lived ripple. |
| Starlight Pounce | A fixed sequence (look, stalk, crouch, wiggle, leap, land) with a new target and distance each time. The leap is a bounded arc. |
| Feline Ballet | A wire cat eases between bow, arch, reach, sit and curl under a changing viewpoint, with a moving spectrum. |
| Whiskers in the Dark | Only a face. It fades in, follows a spark with its eyes, gives a slow blink and vanishes completely. |
| Pawprint Nebula | Each paw leaves a print where it lands. The print breaks into motes that link up like constellations and fade. |
| Kitty & Yarn | The ball moves only when a paw touches it, rolls with friction, and trails a loose strand. |
| Moonlit Companions | Two cats meet nose to nose, circle, sit side by side under a small crescent and part. |
| Feline Constellation | Stars on springs gather on the outline of a cat, move with it and scatter. |

## Measured cost

Measured with `frames` on an Apple M-series Mac at 960×540 (simulation and scene building only, not WPF drawing): up to 0.3 ms per frame for the first twenty and between 0.4 and 1.3 ms for the cats, whose outline is computed anew for every frame. At most about 1600 primitives. For comparison, a frame lasts 33 ms at the default 30 FPS. Drawing cost on Windows depends on the GPU; read it from the log as described in [ARCHITECTURE.md](ARCHITECTURE.md#rendering).
