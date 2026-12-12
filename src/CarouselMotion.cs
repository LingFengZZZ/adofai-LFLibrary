using System;

namespace LFLibrary
{
    internal sealed class CarouselMotion
    {
        private const double Response = 19;
        private double position, velocity, wheelRemainder;
        public float Position { get { return (float)position; } }
        public int Target { get; private set; }
        public bool Moving { get { return position != Target; } }

        public void Reset(int index, int count)
        {
            Target = Bound(index, count);
            position = Target;
            velocity = wheelRemainder = 0;
        }

        public void Aim(int index, int count)
        {
            Target = Bound(index, count);
            if (position == Target) velocity = 0;
        }

        public void Wheel(float delta, int count)
        {
            wheelRemainder = Math.Max(-8, Math.Min(8, wheelRemainder + delta));
            int steps = (int)wheelRemainder;
            wheelRemainder -= steps;
            Aim(Target + steps, count);
        }

        public void Advance(float dt)
        {
            if (!Moving || dt <= 0) return;
            // Exact critically damped spring step. The curve is independent of frame rate.
            double error = position - Target;
            double momentum = velocity + Response * error;
            double decay = Math.Exp(-Response * dt);
            double nextError = (error + momentum * dt) * decay;
            velocity = (velocity - Response * momentum * dt) * decay;
            if (nextError * error <= 0 || (Math.Abs(nextError) < .001 && Math.Abs(velocity) < .02))
            {
                position = Target;
                velocity = 0;
            }
            else position = Target + nextError;
        }

        public static int Bound(int index, int count) { return Math.Max(0, Math.Min(count - 1, index)); }
    }
}
