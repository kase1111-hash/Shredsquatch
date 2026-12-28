using System;

namespace Shredsquatch.Audio.Synth
{
    /// <summary>
    /// Renders every sound effect and ambience loop procedurally. Pure math: no engine types,
    /// no mutable shared state, and the same samples on every call.
    /// </summary>
    public static partial class SoundSynth
    {
        /// <summary>Sample rate of every buffer <see cref="Render"/> returns.</summary>
        public const int SampleRate = 44100;

        /// <summary>Number of <see cref="SoundId"/> values, for iterating 0..Count-1 without Enum.GetValues.</summary>
        public const int Count = (int)SoundId.StormLoop + 1;

        /// <summary>True for the *Loop ids, whose buffers repeat seamlessly.</summary>
        public static bool IsLoop(SoundId id)
        {
            return id >= SoundId.WindLoop && id <= SoundId.StormLoop;
        }

        /// <summary>
        /// Renders one sound as mono samples in [-1, 1] at <see cref="SampleRate"/>.
        /// Allocates a new buffer each call, so cache the result.
        /// </summary>
        public static float[] Render(SoundId id)
        {
            // Each sound draws from its own stream, so retuning one never changes another
            var rng = new Rng((uint)id * 7919u + 17u);

            switch (id)
            {
                case SoundId.Jump: return Jump(ref rng);
                case SoundId.ChargeFull: return ChargeFull(ref rng);
                case SoundId.SkateScrape: return SkateScrape(ref rng);
                case SoundId.StickTap: return StickTap(ref rng);
                case SoundId.PuckHit: return PuckHit(ref rng);
                case SoundId.GoalHorn: return GoalHorn(ref rng);
                case SoundId.StoneClack: return StoneClack(ref rng);
                case SoundId.StonePush: return StonePush(ref rng);
                case SoundId.LandSoft: return LandSoft(ref rng);
                case SoundId.LandHard: return LandHard(ref rng);
                case SoundId.Crash: return Crash(ref rng);
                case SoundId.Recover: return Recover(ref rng);
                case SoundId.NearMiss: return NearMiss(ref rng);

                case SoundId.GrabStart: return GrabStart(ref rng);
                case SoundId.TrickSmall: return TrickSmall();
                case SoundId.TrickBig: return TrickBig(ref rng);
                case SoundId.ComboUp: return ComboUp(ref rng);
                case SoundId.GrindStart: return GrindStart(ref rng);
                case SoundId.GrindEnd: return GrindEnd(ref rng);
                case SoundId.GrindFail: return GrindFail(ref rng);

                case SoundId.Coin: return Coin();
                case SoundId.GoldenBoardOn: return GoldenBoardOn();
                case SoundId.NitroOn: return NitroOn(ref rng);
                case SoundId.RepellentOn: return RepellentOn(ref rng);
                case SoundId.PowerupExpire: return PowerupExpire();

                case SoundId.SasquatchRoar: return SasquatchRoar(ref rng);
                case SoundId.SasquatchGrowl: return SasquatchGrowl(ref rng);
                case SoundId.SasquatchFootstep: return SasquatchFootstep(ref rng);
                case SoundId.SasquatchCatch: return SasquatchCatch(ref rng);
                case SoundId.Heartbeat: return Heartbeat(ref rng);

                case SoundId.UiMove: return UiMove(ref rng);
                case SoundId.UiSelect: return UiSelect();
                case SoundId.UiBack: return UiBack();
                case SoundId.UiPause: return UiPause();
                case SoundId.RunStart: return RunStart(ref rng);
                case SoundId.GameOver: return GameOver(ref rng);
                case SoundId.NewBest: return NewBest();
                case SoundId.Achievement: return Achievement();

                case SoundId.BoulderWarning: return BoulderWarning();
                case SoundId.BoulderImpact: return BoulderImpact(ref rng);
                case SoundId.GustWarning: return GustWarning(ref rng);

                case SoundId.CheerSmall: return CheerSmall(ref rng);
                case SoundId.CheerBig: return CheerBig(ref rng);
                case SoundId.FearGasp: return FearGasp(ref rng);
                case SoundId.FearYelp: return FearYelp(ref rng);
                case SoundId.Oof: return Oof(ref rng);
                case SoundId.FallScream: return FallScream(ref rng);
                case SoundId.Phew: return Phew(ref rng);
                case SoundId.SoldierHup: return SoldierHup(ref rng);
                case SoundId.SoldierHooAh: return SoldierHooAh(ref rng);
                case SoundId.BunnySqueak: return BunnySqueak(ref rng);
                case SoundId.HikerYooHoo: return HikerYooHoo(ref rng);
                case SoundId.HeroHyah: return HeroHyah(ref rng);
                case SoundId.NeonWhoo: return NeonWhoo(ref rng);

                case SoundId.SnowballThrow: return SnowballThrow(ref rng);
                case SoundId.ToyGunPop: return ToyGunPop(ref rng);
                case SoundId.SnowballHit: return SnowballHit(ref rng);
                case SoundId.PelletHit: return PelletHit(ref rng);
                case SoundId.ScorePop: return ScorePop();
                case SoundId.BalloonPop: return BalloonPop(ref rng);
                case SoundId.SnowmanTopple: return SnowmanTopple(ref rng);
                case SoundId.SignClang: return SignClang(ref rng);
                case SoundId.SignKnock: return SignKnock(ref rng);
                case SoundId.LightsOut: return LightsOut(ref rng);
                case SoundId.AimIn: return AimIn(ref rng);
                case SoundId.ViewSwitch: return ViewSwitch(ref rng);

                case SoundId.NpcChatterLow: return NpcLine(ref rng, Tune.Chatter, false);
                case SoundId.NpcChatterHigh: return NpcLine(ref rng, Tune.Chatter, true);
                case SoundId.NpcCheerLow: return NpcLine(ref rng, Tune.Cheer, false);
                case SoundId.NpcCheerHigh: return NpcLine(ref rng, Tune.Cheer, true);
                case SoundId.NpcAngryLow: return NpcLine(ref rng, Tune.Angry, false);
                case SoundId.NpcAngryHigh: return NpcLine(ref rng, Tune.Angry, true);
                case SoundId.NpcScaredLow: return NpcLine(ref rng, Tune.Scared, false);
                case SoundId.NpcScaredHigh: return NpcLine(ref rng, Tune.Scared, true);
                case SoundId.NpcWhoosh: return NpcWhoosh(ref rng);

                case SoundId.SasquatchDazed: return SasquatchDazed(ref rng);
                case SoundId.CrevasseCreak: return CrevasseCreak(ref rng);
                case SoundId.CrevasseFall: return CrevasseFall(ref rng);
                case SoundId.CrevasseSquash: return CrevasseSquash(ref rng);

                case SoundId.BirdFlush: return BirdFlush(ref rng);
                case SoundId.ElkSnort: return ElkSnort(ref rng);
                case SoundId.ElkBugle: return ElkBugle(ref rng);
                case SoundId.ElkHooves: return ElkHooves(ref rng);
                case SoundId.BearHuff: return BearHuff(ref rng);
                case SoundId.BearGrowl: return BearGrowl(ref rng);
                case SoundId.BearRoar: return BearRoar(ref rng);
                case SoundId.BearStumble: return BearStumble(ref rng);
                case SoundId.FoxYip: return FoxYip(ref rng);
                case SoundId.FoxHide: return FoxHide(ref rng);
                case SoundId.RabbitThump: return RabbitThump(ref rng);
                case SoundId.RabbitDash: return RabbitDash(ref rng);
                case SoundId.PlantRustle: return PlantRustle(ref rng);

                case SoundId.EscapeRoar: return EscapeRoar(ref rng);
                case SoundId.AvalancheRush: return AvalancheRush(ref rng);
                case SoundId.Stomp: return Stomp(ref rng);
                case SoundId.PerfectPop: return PerfectPop(ref rng);
                case SoundId.GatePass: return GatePass(ref rng);
                case SoundId.GateMiss: return GateMiss(ref rng);
                case SoundId.CarHorn: return CarHorn(ref rng);
                case SoundId.PlowScrape: return PlowScrape(ref rng);
                case SoundId.TownBells: return TownBells(ref rng);

                case SoundId.TillPrint: return TillPrint(ref rng);
                case SoundId.TillRing: return TillRing(ref rng);
                case SoundId.GapCleared: return GapCleared();
                case SoundId.BikeBell: return BikeBell(ref rng);
                case SoundId.BikeClatter: return BikeClatter(ref rng);
                case SoundId.BeltOn: return BeltOn(ref rng);

                case SoundId.IceGroan: return IceGroan(ref rng);
                case SoundId.IceCrack: return IceCrack(ref rng);
                case SoundId.IceBreak: return IceBreak(ref rng);
                case SoundId.WaterBob: return WaterBob(ref rng);
                case SoundId.SpringSplash: return SpringSplash(ref rng);

                case SoundId.SasquatchMunch: return SasquatchMunch(ref rng);
                case SoundId.SecretJingle: return SecretJingle(ref rng);
                case SoundId.BananaSplat: return BananaSplat(ref rng);
                case SoundId.PeelSlip: return PeelSlip(ref rng);

                case SoundId.SleighBells: return SleighBells(ref rng);
                case SoundId.IcicleCrack: return IcicleCrack(ref rng);
                case SoundId.IcicleShatter: return IcicleShatter(ref rng);
                case SoundId.DartThrow: return DartThrow(ref rng);
                case SoundId.DartThud: return DartThud(ref rng);
                case SoundId.FishBite: return FishBite(ref rng);
                case SoundId.ReelClick: return ReelClick(ref rng);
                case SoundId.FishSplash: return FishSplash(ref rng);
                case SoundId.LineSnap: return LineSnap(ref rng);
                case SoundId.ToastFlare: return ToastFlare(ref rng);
                case SoundId.PuckSlide: return PuckSlide(ref rng);
                case SoundId.PuckKnock: return PuckKnock(ref rng);
                case SoundId.GauntletHorn: return GauntletHorn(ref rng);
                case SoundId.MooseSnort: return MooseSnort(ref rng);
                case SoundId.MooseHooves: return MooseHooves(ref rng);
                case SoundId.MooseHit: return MooseHit(ref rng);
                case SoundId.OwlHoot: return OwlHoot(ref rng);
                case SoundId.OwlWings: return OwlWings(ref rng);
                case SoundId.DogBark: return DogBark(ref rng);

                case SoundId.WindLoop: return WindLoop(ref rng);
                case SoundId.SnowLoop: return SnowLoop(ref rng);
                case SoundId.GrindLoop: return GrindLoop(ref rng);
                case SoundId.BreathLoop: return BreathLoop(ref rng);
                case SoundId.RumbleLoop: return RumbleLoop(ref rng);
                case SoundId.IceLoop: return IceLoop(ref rng);
                case SoundId.StoneLoop: return StoneLoop(ref rng);
                case SoundId.SweepLoop: return SweepLoop(ref rng);
                case SoundId.BeltLoop: return BeltLoop(ref rng);
                case SoundId.StormLoop: return StormLoop(ref rng);

                default: throw new ArgumentOutOfRangeException(nameof(id));
            }
        }
    }
}
