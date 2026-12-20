using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace CasinoHeist
{
    internal sealed class Visit
    {
        public int Id, Seq;
        public double PhaseStart;
        public int LastPhase = -1;
        public Vector3 Hatch, Basement, Hint;
        public bool Open, Pushed, Ending;
        public Cover Cover;
        public View Table;
    }

    internal static class Net
    {
        const byte Code = 162;
        const int Protocol = 5;
        public static double Clock => SemiFunc.IsMultiplayer() ? PhotonNetwork.Time : Time.time;
        public static void Publish(Visit v)
        {
            if (v.LastPhase != (int)v.Table.Phase) { v.LastPhase = (int)v.Table.Phase; v.PhaseStart = Clock; }
            if (!SemiFunc.IsMultiplayer() || !PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient) return;
            object[] payload = { "CHS",Protocol,v.Id,++v.Seq,
                new[]{ v.Hatch.x,v.Hatch.y,v.Hatch.z,v.Basement.x,v.Basement.y,v.Basement.z,v.Hint.x,v.Hint.y,v.Hint.z },
                v.Open,v.Pushed,(int)v.Cover,v.Ending,Wire.Pack(v.Table),v.PhaseStart };
            PhotonNetwork.RaiseEvent(Code, payload, new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
        }

        public static void Request(Visit v, Move move, int arg, int serial)
        {
            if (!PhotonNetwork.InRoom || PhotonNetwork.IsMasterClient) return;
            object[] payload = { "CHA", Protocol, v.Id, v.Table.Round, (int)move, arg, serial, v.Table.Revision };
            PhotonNetwork.RaiseEvent(Code, payload, new RaiseEventOptions { Receivers = ReceiverGroup.MasterClient }, SendOptions.SendReliable);
        }

        public static void Receive(Casino game, EventData e)
        {
            if (e.Code != Code || !(e.CustomData is object[] p) || p.Length < 4 ||
                !(p[0] is string tag) || !(p[1] is int version) || version != Protocol ||
                !(p[2] is int id) || !(p[3] is int number)) return;
            if (tag == "CHA" && Casino.Host && p.Length == 8 && p[4] is int action && action >= 0 &&
                action <= (int)Move.PushCover && p[5] is int arg && p[6] is int serial && p[7] is int revision)
                game.RemoteAction(e.Sender, id, number, (Move)action, arg, serial, revision);
            if (tag != "CHS" || Casino.Host || e.Sender != PhotonNetwork.MasterClient?.ActorNumber ||
                p.Length != 11 || !(p[10] is double stamp) || double.IsNaN(stamp) || double.IsInfinity(stamp) || !(p[4] is float[] a) || a.Length != 9 || !(p[5] is bool open) ||
                !(p[6] is bool pushed) || !(p[7] is int cover) || cover < 0 || cover > 2 ||
                !(p[8] is bool ending) || !(p[9] is byte[] data) || data.Length > 1024) return;
            foreach (float f in a) if (float.IsNaN(f) || Mathf.Abs(f) > 100000) return;
            game.Accept(new Visit
            {
                Id = id,
                Seq = number,
                PhaseStart = stamp,
                Hatch = new Vector3(a[0], a[1], a[2]),
                Basement = new Vector3(a[3], a[4], a[5]),
                Hint = new Vector3(a[6], a[7], a[8]),
                Open = open,
                Pushed = pushed,
                Cover = (Cover)cover,
                Ending = ending,
                Table = Wire.Read(data)
            });
        }
    }
}
