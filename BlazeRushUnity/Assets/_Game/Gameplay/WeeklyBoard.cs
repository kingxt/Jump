using System;
using System.Runtime.InteropServices;
using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public partial class ClimbSession
    {
        #pragma warning disable 0649 // GameKit JSON fields
        [Serializable] private class Entry
        {
            public int rank, score;
            public string alias;
            public bool me;
        }
        [Serializable] private class Board
        {
            public Entry[] entries;
            public int request, week, confirmed, rank, score;
            public bool global, failed;
        }

        #pragma warning restore 0649
        private Board board, friends;

        private Entry NearestRival()
        {
            if(friends==null || friends.week!=records.week || friends.entries==null) return null;
            Entry nearest=null;
            foreach(var e in friends.entries)
            {
                if(e.me || e.score<=records.weekly || (nearest!=null && e.score>=nearest.score)) continue;
                nearest=e;
            }
            return nearest;
        }

        private bool loading, connected, global;
        private float timeout = 0;
        private int boardPage, request;
        private static readonly string LeaderboardID = "com.jzzz.blazerush.height.v" + ClimbRoute.Version;
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void BlazeShare(string text, string title, string imagePath);
        [DllImport("__Internal")] static extern void BlazeAuthenticate(string host, [MarshalAs(UnmanagedType.I1)] bool interactive);
        [DllImport("__Internal")] static extern void BlazeScores(string host, string player, string boardID,
            int request, int week, int score, [MarshalAs(UnmanagedType.I1)] bool global);
#endif
        private void ShareWeeklyScore()
        {
            records.Refresh(Today);
            int meters=records.weekly;
            if(meters<=0)
            {
                Notice(Copy.runFirst);
                return;
            }
            string message=string.Format(Copy.shareMessage,meters);
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            if(!sharing) StartCoroutine(ShareResult(Copy,meters,message));
#else
            GUIUtility.systemCopyBuffer=message;
            Notice(Copy.copied);
#endif
        }

#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
        private bool sharing;

        private System.Collections.IEnumerator ShareResult(PanelText copy,int meters,string message)
        {
            sharing=true;
            // Leave IMGUI before changing the render target. Capture the score and
            // locale at tap time even if the leaderboard updates during this frame.
            yield return new WaitForEndOfFrame();
            try
            {
                string title=copy.gameTitle+" · "+meters+" m";
                string path=null;
                try
                {
                    path=ScoreCard.Save(copy,meters,true);
                }
                catch(Exception e)
                {
                    Debug.LogWarning("Score card unavailable, sharing the score as text: "+e.Message);
                }
#if UNITY_IOS
                BlazeShare(message,title,path);
#else
                if(!AndroidPlatform.Share(message,title,path))
                {
                    GUIUtility.systemCopyBuffer=message;
                    Notice(copy.copied);
                }
#endif
            }
            finally { sharing=false; }
        }
#endif

        private void PollBoard()
        {
            if(loading && Time.realtimeSinceStartup>timeout)
            {
                loading=false;
                if(page==Page.Board) Notice(Copy.offline);
            }
        }

        [UnityEngine.Scripting.Preserve]
        public void ReceivePlayer(string player)
        {
            bool attempted=loading && !connected;
            loading=false;
            connected=!string.IsNullOrEmpty(player);
            board=friends=null;
            records.Refresh(Today);
            records.SelectPlayer(player);
            Save();
            if(connected) SyncRecord();
            else if(attempted && page==Page.Board) Notice(Copy.offline);
        }

        private void SyncRecord(bool login=false)
        {
            if(loading || (!connected && !login)) return;
#if UNITY_IOS && !UNITY_EDITOR
            records.Refresh(Today);
            loading=true;
            timeout=Time.realtimeSinceStartup+30;
            if(!connected) BlazeAuthenticate(gameObject.name,true);
            else BlazeScores(gameObject.name,records.weeklyPlayer,LeaderboardID,++request,
                records.week,records.PendingScore,global);
#else
            Notice(Copy.unavailable);
#endif
        }

        [UnityEngine.Scripting.Preserve]
        public void ReceiveScores(string data)
        {
            var response=JsonUtility.FromJson<Board>(data);
            if(!loading || !connected || response==null || response.request!=request) return;
            loading=false;
            if(response.failed || response.week!=Today)
            {
                if(page==Page.Board) Notice(Copy.offline);
                return;
            }
            records.Refresh(Today);
            records.ConfirmScore(response.confirmed,response.score);
            Save();
            if(!response.global) friends=response;
            board=response;
            boardPage=0;
            // A run may finish while the previous request is still in flight.
            if(records.PendingScore>0) SyncRecord();
        }

        private static bool LocalBoard => Application.platform == RuntimePlatform.Android;

        private static string BoardLabel => LocalBoard ? Copy.weekly : Copy.rankings;

        private void OpenBoard()
        {
            page=Page.Board;
            records.Refresh(Today);
            if(!LocalBoard) SyncRecord();
        }

        private void BoardActions(float y)
        {
            if(IconButton(-73,y,"Icon-share",Copy.shareWeekly,false)) ShareWeeklyScore();
            if(IconButton(73,y,"Icon-home",Copy.home,false)) Home();
        }

        private void DrawLocalBoard()
        {
            Header(string.Format(Copy.week,records.week),Copy.weekly);
            Stats(-98);
            Label(At(0,-18,280,32),Copy.local,14,Fog);
            BoardActions(87);
        }

        private void DrawBoard()
        {
            if(LocalBoard)
            {
                DrawLocalBoard();
                return;
            }
            Header(string.Format(Copy.week,records.week),Copy.boardTitle);
            if(Button(R(-141,-141,137,38),Copy.friends,!global,!loading))
            { global=false;SyncRecord(true); }
            if(Button(R(4,-141,137,38),Copy.global,global,!loading))
            { global=true;SyncRecord(true); }
            bool current=board!=null && board.global==global && board.week==Today;
            int count=current && board.entries!=null ? board.entries.Length:0;
            if(count>0)
            {
                for(int i=0;i<4;i++)
                {
                    int index=boardPage*4+i;
                    if(index>=count) break;
                    var entry=board.entries[index];
                    Rect row=R(-141,-93+39*i,282,36);
                    Panel(row,entry.me?Tile:new Color(.12f,.14f,.22f));
                    Number(R(-141,-93+39*i,48,36),"#"+entry.rank,13,Fog);
                    Label(R(-91,-93+39*i,136,36),entry.alias,13,Color.white,true,TextAnchor.MiddleLeft);
                    Number(R(45,-93+39*i,88,36),entry.score+" m",16,Mint,TextAnchor.MiddleRight);
                }
                if(boardPage>0 && Button(R(-141,66,44,30),"‹")) boardPage--;
                if((boardPage+1)*4<count && Button(R(97,66,44,30),"›")) boardPage++;
            }
            else Label(R(-150,-80,300,103),loading?Copy.loading:current?
                Copy.empty:connected?Copy.offline:Copy.signIn,13,Fog);
            string rank=current && board.rank>0?"#"+board.rank+"    ":"";
            Label(R(-94,65,188,32),rank+string.Format(Copy.me,records.weekly),15,Gold,true);
            if(Button(R(-140,108,280,45),loading?Copy.loading:connected?Copy.refresh:Copy.connect,true,!loading)) SyncRecord(true);
            BoardActions(201);
        }
    }
}
