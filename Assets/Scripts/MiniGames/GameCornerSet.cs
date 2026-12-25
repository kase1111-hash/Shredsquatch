using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// The mark of the lodge's game corner: the rug under the mat, on the floor and falling with it, and the sign that hangs
    /// over it from the beam across the lobby. Nothing solid. One for the whole mountain, put down in the lodge the rider comes to.
    /// </summary>
    public sealed class GameCornerSet
    {
        /// <summary>The sign hangs from the lobby's beam at this v, its middle so far over the floor there (m).</summary>
        public const double SignV = 133.2, SignOver = 4.9;

        /// <summary>The beam, over the floor at the doors (LodgeHallArt's ties across the lobby).</summary>
        private const double BeamOverDoors = 11.3;

        private const float HalfWidth = (float)(LodgeGamePlace.RugX1 - LodgeGamePlace.RugX0) * 0.5f, Length = (float)(LodgeGamePlace.RugV1 - LodgeGamePlace.RugV0);
        private const double MiddleX = (LodgeGamePlace.RugX0 + LodgeGamePlace.RugX1) * 0.5;

        private static readonly Func<ArtModel> BuildRug = () => GameCornerArt.Rug(HalfWidth, Length);
        private static readonly Func<ArtModel> BuildSign = () => GameCornerArt.Sign(MiniGameText.Corner,
            (float)(LodgeFloor.Height(LodgePlan.DoorsV) + BeamOverDoors - LodgeFloor.Height(SignV) - SignOver));

        private GameObject _root;
        private Transform _rug, _sign;

        public bool IsShown => _root != null && _root.activeSelf;

        /// <summary>In this lodge. floor: the course height of the floor at course z on the lane's middle.</summary>
        public void Place(Transform parent, int seed, int cycle, int lane, double floorAtRug, double floorAtSign)
        {
            if (_root == null)
            {
                _root = new GameObject("GameCorner");
                _root.transform.SetParent(parent, false);
                _rug = MiniGameModels.Attach("GameRug", BuildRug, _root.transform, MiniGameModels.Template);
                _sign = MiniGameModels.Attach("GameSign", BuildSign, _root.transform, MiniGameModels.Template);
            }

            double start = CourseMap.SectionStart(CourseSection.Lodge, cycle);
            float x = (float)(lane * CourseMap.LodgeLanePitch + LodgePlan.SideOf(seed, cycle, lane) * MiddleX);
            _rug.SetPositionAndRotation(new Vector3(x, CourseOrigin.WorldY(floorAtRug), CourseOrigin.WorldZ(start + LodgeGamePlace.RugV0)),
                Quaternion.LookRotation(new Vector3(0f, -(float)LodgeFloor.TreadGrade, 1f), Vector3.up));
            _sign.SetPositionAndRotation(new Vector3(x, CourseOrigin.WorldY(floorAtSign + SignOver), CourseOrigin.WorldZ(start + SignV)), Quaternion.identity);
            _root.SetActive(true);
        }

        public void Hide()
        {
            if (_root != null) _root.SetActive(false);
        }

        public void Destroy()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
        }
    }
}
