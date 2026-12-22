namespace OledSentinel.Core.Animation.Effects;

/// <summary>Neurons grow outward by branching; impulses race from the soma to the tips; old dendrites fade.</summary>
public sealed class Synapse : Effect
{
    private const int MaxNodes = 130;
    private const int MaxPulses = 14;
    private const float Life = 24;

    private static readonly Rgb Dendrite = new(80, 110, 210);
    private static readonly Rgb Impulse = new(150, 235, 255);

    private Neuron[] _neurons = [];

    protected override void Reset()
    {
        _neurons = new Neuron[Count(3)];
        for (int i = 0; i < _neurons.Length; i++)
        {
            _neurons[i] = Spawn(-i * 5f);
        }
    }

    private Neuron Spawn(float age)
    {
        // The whole network drifts, so not even the soma stays on the same pixels.
        Neuron n = new() { Age = age, Drift = MathUtil.Polar(Angle(), Range(9, 15) * U) };
        // Prefer a location away from the others so networks do not pile up.
        Vector2 best = RandomPoint(200 * U);
        for (int i = 0; i < 5; i++)
        {
            Vector2 candidate = RandomPoint(200 * U);
            if (Nearest(candidate) > Nearest(best))
            {
                best = candidate;
            }
        }

        n.Nodes.Add(new Node(best, -1, 0, 0));
        int roots = Rng.Next(4, 7);
        float offset = Angle();
        for (int i = 0; i < roots; i++)
        {
            n.Tips.Add(new Tip(0, offset + i * MathF.Tau / roots + Range(-0.3f, 0.3f), Range(0, 0.4f), Rng.Next(12, 19)));
        }

        return n;
    }

    private float Nearest(Vector2 p) =>
        _neurons.Where(n => n is not null).Select(n => Vector2.Distance(n.Nodes[0].Position, p)).DefaultIfEmpty(float.MaxValue).Min();

    protected override void Step(float dt)
    {
        for (int i = 0; i < _neurons.Length; i++)
        {
            Neuron n = _neurons[i];
            n.Age += dt;
            n.Offset += n.Drift * dt;
            if (n.Age > Life)
            {
                _neurons[i] = Spawn(0);
            }
            else if (n.Age > 0)
            {
                Grow(n, dt);
                Fire(n, dt);
            }
        }
    }

    private void Grow(Neuron n, float dt)
    {
        for (int i = n.Tips.Count - 1; i >= 0; i--)
        {
            Tip tip = n.Tips[i];
            tip = tip with { Wait = tip.Wait - dt };
            if (tip.Wait > 0)
            {
                n.Tips[i] = tip;
                continue;
            }

            Node parent = n.Nodes[tip.Node];
            if (tip.Remaining <= 0 || n.Nodes.Count >= MaxNodes)
            {
                n.Tips.RemoveAt(i);
                continue;
            }

            float heading = tip.Heading + Range(-0.32f, 0.32f);
            Vector2 p = parent.Position + MathUtil.Polar(heading, Range(13, 21) * U);
            n.Nodes.Add(new Node(p, tip.Node, n.Age, parent.Depth + 1));
            int node = n.Nodes.Count - 1;
            float wait = Range(0.12f, 0.26f);
            n.Tips[i] = new Tip(node, heading, wait, tip.Remaining - 1);
            if (Chance(0.2f) && tip.Remaining > 3)
            {
                float side = Chance(0.5f) ? 1 : -1;
                n.Tips.Add(new Tip(node, heading + side * Range(0.5f, 1.0f), wait, tip.Remaining - 3));
            }
        }
    }

    private void Fire(Neuron n, float dt)
    {
        n.NextPulse -= dt;
        if (n.NextPulse <= 0 && n.Nodes.Count > 25 && n.Pulses.Count < MaxPulses)
        {
            // Walk back from a random node to the soma to obtain the route.
            List<int> route = [];
            for (int k = Rng.Next(n.Nodes.Count / 2, n.Nodes.Count); k >= 0; k = n.Nodes[k].Parent)
            {
                route.Add(k);
            }

            route.Reverse();
            n.Pulses.Add(new Pulse(route, 0));
            n.NextPulse = Range(0.25f, 1.1f);
        }

        for (int i = n.Pulses.Count - 1; i >= 0; i--)
        {
            Pulse p = n.Pulses[i] with { Progress = n.Pulses[i].Progress + dt * 13 };
            if (p.Progress > p.Route.Count + 5)
            {
                n.Pulses.RemoveAt(i);
            }
            else
            {
                n.Pulses[i] = p;
            }
        }
    }

    public override void Draw(Scene scene)
    {
        foreach (Neuron n in _neurons)
        {
            if (n.Age <= 0)
            {
                continue;
            }

            float life = MathUtil.Envelope(n.Age, Life, 0.8f, 6);
            for (int i = 1; i < n.Nodes.Count; i++)
            {
                Node node = n.Nodes[i];
                float grown = MathUtil.Smooth((n.Age - node.Born) / 0.5f);
                float faded = MathF.Exp(-Math.Max(0, n.Age - node.Born - 3) * 0.12f);
                Vector2 from = n.At(node.Parent);
                scene.Line(from, Vector2.Lerp(from, n.At(i), grown), (1.9f - 0.05f * node.Depth) * U, Dendrite, 0.62f * faded * life);
            }

            foreach (Pulse p in n.Pulses)
            {
                DrawPulse(scene, n, p, life);
            }

            Vector2 soma = n.At(0);
            float beat = 0.5f + 0.5f * MathF.Sin(Time * 1.3f + n.Nodes[0].Position.X);
            scene.Glow(soma, 24 * U, new(130, 120, 255), (0.25f + 0.2f * beat) * life);
            scene.Disc(soma, 3.4f * U, new(190, 200, 255), 0.6f * life);
        }
    }

    private void DrawPulse(Scene scene, Neuron n, Pulse p, float life)
    {
        for (int i = 1; i < p.Route.Count; i++)
        {
            float behind = p.Progress - i;
            if (behind is > -1 and < 5)
            {
                float a = behind < 0 ? 1 + behind : 1 - behind / 5;
                scene.Line(n.At(p.Route[i - 1]), n.At(p.Route[i]), 2.1f * U, Impulse, 0.75f * a * a * life);
            }
        }

        int at = (int)p.Progress;
        if (at + 1 < p.Route.Count)
        {
            Vector2 head = Vector2.Lerp(n.At(p.Route[at]), n.At(p.Route[at + 1]), p.Progress - at);
            scene.Glow(head, 12 * U, Impulse, 0.55f * life);
            scene.Disc(head, 2 * U, new(235, 250, 255), 0.9f * life);
        }
        else
        {
            // The impulse arrives: a small flash at the terminal.
            float a = Math.Clamp(1 - (p.Progress - p.Route.Count + 1) / 5, 0, 1);
            scene.Glow(n.At(p.Route[^1]), 15 * U, new(230, 140, 255), 0.6f * a * life);
        }
    }

    private readonly record struct Node(Vector2 Position, int Parent, float Born, int Depth);

    private readonly record struct Tip(int Node, float Heading, float Wait, int Remaining);

    private readonly record struct Pulse(List<int> Route, float Progress);

    private sealed class Neuron
    {
        public float Age;
        public float NextPulse;
        public Vector2 Drift;
        public Vector2 Offset;
        public List<Node> Nodes { get; } = [];
        public List<Tip> Tips { get; } = [];
        public List<Pulse> Pulses { get; } = [];

        public Vector2 At(int node) => Nodes[node].Position + Offset;
    }
}
