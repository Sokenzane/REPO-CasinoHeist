using System;
using System.IO;
using System.Collections.Generic;

namespace CasinoHeist
{
    internal static class Wire
    {
        static void Cards(BinaryWriter w, List<int> cards)
        {
            w.Write((byte)cards.Count);
            foreach (int c in cards) w.Write((sbyte)c);
        }
        static List<int> Cards(BinaryReader r, bool house)
        {
            int n = r.ReadByte();
            if (n > 24) throw new InvalidDataException();
            var cards = new List<int>(n);
            for (int i = 0; i < n; i++)
            {
                int c = r.ReadSByte();
                if (c >= 52 || c < (house && i == 1 ? -1 : 0)) throw new InvalidDataException();
                cards.Add(c);
            }
            return cards;
        }

        public static byte[] Pack(View s)
        {
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream);
            w.Write(s.Revision);
            w.Write(s.Round);
            w.Write(s.Left);
            w.Write(s.Money);
            w.Write((byte)s.Phase);
            w.Write(s.Seconds);
            w.Write(s.Turn);
            w.Write(s.Tell);
            w.Write(s.Half);
            w.Write(s.Diverted); w.Write(s.Window);
            w.Write((byte)s.Accuser); w.Write(s.Verdict); w.Write(s.Bonus);
            Cards(w, s.Dealer);
            w.Write((byte)s.Seats.Length);
            foreach (var h in s.Seats)
            {
                w.Write(h.Owner);
                w.Write(h.Bet);
                w.Write(h.Paid); w.Write(h.FinalBet);
                w.Write(h.Confirmed); w.Write(h.AllIn);
                w.Write(h.Doubled); w.Write(h.Forfeited);
                Cards(w, h.Cards);
            }
            w.Write((byte)s.History.Count);
            foreach (var row in s.History)
            {
                w.Write(row.Round);
                w.Write(row.TeamNet);
                foreach (var result in row.Results) w.Write((byte)result);
            }
            return stream.ToArray();
        }

        public static View Read(byte[] data)
        {
            using var r = new BinaryReader(new MemoryStream(data));
            var s = new View
            {
                Revision = r.ReadInt32(),
                Round = r.ReadInt32(),
                Left = r.ReadInt32(),
                Money = r.ReadInt32(),
                Phase = (Phase)r.ReadByte(),
                Seconds = r.ReadSingle(),
                Turn = r.ReadInt32(),
                Tell = r.ReadBoolean(),
                Half = r.ReadBoolean(),
                Diverted = r.ReadBoolean(),
                Window = r.ReadBoolean(),
                Accuser = r.ReadByte(),
                Verdict = r.ReadByte(),
                Bonus = r.ReadInt32(),
                Dealer = Cards(r, true),
                Seats = new Hand[r.ReadByte()]
            };
            if (s.Seats.Length < 1 || s.Seats.Length > 6 || s.Turn < -1 || s.Turn >= s.Seats.Length ||
                s.Phase > Phase.Results || !(s.Seconds >= 0 && s.Seconds <= 300) || s.Accuser > s.Seats.Length || s.Verdict > 2 ||
                (s.Verdict != 0 && s.Accuser == 0) || (s.Window && !s.Diverted)) throw new InvalidDataException();
            for (int i = 0; i < s.Seats.Length; i++)
                s.Seats[i] = new Hand
                {
                    Owner = r.ReadInt32(),
                    Bet = r.ReadInt32(),
                    Paid = r.ReadInt32(),
                    FinalBet = r.ReadInt32(),
                    Confirmed = r.ReadBoolean(),
                    AllIn = r.ReadBoolean(),
                    Doubled = r.ReadBoolean(),
                    Forfeited = r.ReadBoolean(),
                    Cards = Cards(r, false)
                };
            int count = r.ReadByte();
            if (count > View.HistoryLimit || (s.Phase == Phase.Results && count == 0)) throw new InvalidDataException();
            for (int j = 0; j < count; j++)
            {
                var row = new RoundSummary { Round = r.ReadInt32(), TeamNet = r.ReadInt64(), Results = new Outcome[s.Seats.Length] };
                if (row.Round <= 0 || row.Round > s.Round || (j > 0 && row.Round != s.History[j - 1].Round - 1) ||
                    row.TeamNet < -6L * int.MaxValue || row.TeamNet > 6L * int.MaxValue) throw new InvalidDataException();
                for (int i = 0; i < row.Results.Length; i++)
                {
                    row.Results[i] = (Outcome)r.ReadByte();
                    if (row.Results[i] > Outcome.Left) throw new InvalidDataException();
                }
                s.History.Add(row);
            }
            if (r.BaseStream.Position != data.Length) throw new InvalidDataException();
            return s;
        }
    }
}
