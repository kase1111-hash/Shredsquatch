namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// What an animal is doing this frame, in the terms its body is posed from. The animal's own
    /// code (its brain) fills one in every frame and hands it to CritterBody.Animate, which picks
    /// the gait, swings the legs, turns the head and blends between poses. Every amount is
    /// clamped by the body, so a brain never has to; all zero is an animal standing still,
    /// looking straight ahead.
    /// </summary>
    public struct CritterMotion
    {
        /// <summary>
        /// Speed over the ground along the way the body faces, metres a second (0 standing). The
        /// body picks the gait from it (walk, trot, gallop) and paces the legs to it, so the
        /// feet do not skate.
        /// </summary>
        public float Speed;

        /// <summary>How fast the facing turns, radians a second; + turns right (clockwise seen from above). Leans the body into the turn.</summary>
        public float TurnRate;

        /// <summary>
        /// Where the head looks, relative to the way the body faces, radians: yaw + to the right,
        /// pitch + down. The body clamps it to what the neck can reach and shares the turn
        /// between the neck and the head (an elk watching the rider go by).
        /// </summary>
        public float LookYaw;
        public float LookPitch;

        /// <summary>0..1: head down at the snow, grazing or sniffing.</summary>
        public float Graze;

        /// <summary>0..1: on guard: head high, ears pricked, tail up, legs braced.</summary>
        public float Alert;

        /// <summary>0..1: lying down. The fox curls up nose to tail; an elk folds its legs under; the bear sits back on its haunches.</summary>
        public float Lie;

        /// <summary>0..1: up on the hind legs (the bear's startle when the chase starts, and its roar when it is tagged).</summary>
        public float Rear;

        /// <summary>0..1: tripped: the front end buckles and the head tucks (the bear hit by a throw).</summary>
        public float Stumble;

        /// <summary>0..1: tobogganing on the belly, forelegs out in front and hind legs trailing (the bear at full speed).</summary>
        public float Slide;

        /// <summary>0..1: ears laid flat back along the neck (the moose, once it has had enough). Only a kind with ears on bones of their own shows it.</summary>
        public float EarsBack;

        /// <summary>0..1: head down and forward behind the antlers, as it comes at somebody (the moose's charge).</summary>
        public float Threat;

        /// <summary>
        /// 0..1: standing, one forefoot goes up and strikes the snow, over and over (the moose's warning). Each
        /// strike is a footfall like any other: it leaves its print.
        /// </summary>
        public float Stamp;

        /// <summary>Off the ground over a drop: the legs reach and tuck instead of stepping, and no feet come down.</summary>
        public bool Airborne;
    }
}
