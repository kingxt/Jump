using UnityEngine;

namespace BlazeRush.Core
{
    // Inward is +1 on the left and -1 on the right. Absolute heights below are
    // in the same rebased coordinate system as the streamed shelves and coins.
    public readonly struct WallRunZone
    {
        public readonly int Inward;
        public readonly float Start, End;
        public const float HipInset = 30;

        WallRunZone(int height, int length, int inward)
        {
            Start = ClimbRoute.StartY + height;
            End = Start + length;
            Inward = inward;
        }

        // The first four faces sit before the wind and forks. Thereafter both
        // faces repeat with the 800 m rebase, clear of the fork and rivets.
        public static WallRunZone At(float y)
        {
            float h = y - ClimbRoute.StartY;
            if (h < 0) return default;
            int block = Mathf.FloorToInt(h / 4000);
            if (block == 0) return new WallRunZone(1800,1000,1);
            if (block < 4) return new WallRunZone(block*4000+1650,1000,block%2==1 ? -1 : 1);
            return new WallRunZone(block*4000+150,900,block%2==0 ? -1 : 1);
        }

        public bool Contains(float y) => Inward != 0 && y >= Start && y < End;
        public float Edge(float left,float right) => Inward > 0 ? left : right;
        public float Lane(float left,float right) => Edge(left,right)+Inward*HipInset;
    }

    public partial class BlazePhysicsEngine
    {
        const float WallSpeed = 750;
        public const float WallStride = 100;
        public int WallInward { get; private set; }
        public bool WallRunning => WallInward != 0;
        public bool ShowWallApproach => Endless && !IsInvincibleRush && lastWallMeters==0 &&
            PeakMeters>=140 && PeakMeters<210;
        public float WallDistance { get; private set; }
        private float wallEnd;
        private int lastWallMeters;

        private void TryEnterWall(ref Vector2 pos,float left,float right)
        {
            if (!Endless || OnCord || WallRunning || IsInvincibleRush || VelU.y < -150) return;
            var zone = WallRunZone.At(pos.y);
            if (!zone.Contains(pos.y) || pos.y > zone.End-80) return;
            int start = ClimbRoute.Meters(zone.Start,OffsetMeters);
            // Require a deliberate approach. Ignore a shallow scrape, a rush
            // passing through, and any return to a face already used this run.
            if (start <= lastWallMeters || -VelU.x*zone.Inward < 80 ||
                (pos.x-zone.Edge(left,right))*zone.Inward > HipContact) return;

            lastWallMeters = start;
            wallEnd = zone.End;
            WallInward = zone.Inward;
            WallDistance = 0;
            ActiveCord = default;
            chargedTarget = null;
            pos.x = zone.Lane(left,right);
            VelU = Vector2.up*WallSpeed;
            OnActionEvent?.Invoke(RunnerActionEvent.WallRunStarted,pos,WallInward);
        }

        // Contact is at the outside shoe, slightly before the torso hits the cliff.
        const float HipContact = WallRunZone.HipInset - 4;

        private void StepWall(ref Vector2 pos)
        {
            int step = Mathf.FloorToInt(WallDistance/WallStride);
            float rise = Mathf.Min(WallSpeed*FIXED_DT,wallEnd-pos.y);
            WallDistance += rise;
            pos.y += rise;
            GetCorridorBounds(pos.y,out float l,out float r);
            pos.x = (WallInward>0 ? l : r)+WallInward*WallRunZone.HipInset;
            if (pos.y >= wallEnd) LeaveWall(pos);
            else if (Mathf.FloorToInt(WallDistance/WallStride) != step)
                OnActionEvent?.Invoke(RunnerActionEvent.WallFootstep,pos,WallInward);
        }

        public bool TryWallJump()
        {
            if (!WallRunning || State != RunState.Playing) return false;
            LeaveWall(PosU);
            return true;
        }

        private void LeaveWall(Vector2 pos)
        {
            int inward = WallInward;
            WallInward = 0;
            GetCorridorBounds(pos.y,out float l,out float r);
            // Aim toward the middle by the apex, compensating for crosswinds.
            float push = inward*Mathf.Clamp((r-l)*.8f,150,270)-WindAt(pos.y)*.32f;
            VelU = new Vector2(push,Mathf.Sqrt(2*Consts.gravityU*400));
            OnActionEvent?.Invoke(RunnerActionEvent.WallRunEnded,pos,inward);
        }
    }
}
