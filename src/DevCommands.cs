using System;
using System.Collections.Generic;
using static CasinoHeist.DevCommand;

namespace CasinoHeist
{
    // The same commands, for the Dev Menu's F9 window. Team money and "win the level" are in its general tools.
    internal sealed partial class DevMenu
    {
        internal IEnumerable<Dictionary<string, object>> Commands()
        {
            string Blocked() => !Casino.Host ? Lang.T("Host only.", "Hôte seulement.")
                : !Casino.Instance || !Casino.Instance.TableReady ? Lang.T("Only in the shop, once the hatch is there.", "Seulement au magasin, une fois la trappe posée.") : null;
            Dictionary<string, object> Line(string id, string category, int row, Func<string> value = null, Action<int> change = null) =>
                Make(id, category, () => Rows[row], () => status = Casino.Instance.DebugAction(row, card), value, change, null, Blocked);

            yield return Line("hatch", Moves, 4);
            yield return Line("table", Moves, 5);
            yield return Line("open", Actions, 6);
            yield return Line("card", Actions, 8, () => Blackjack.Label(card), step => card = (card + step + 52) % 52);
            yield return Line("cheat", Actions, 9);
            yield return Line("bluff", Actions, 13);
            yield return Line("deal", Actions, 12);
            yield return Line("limit", Settings, 10);
            yield return Line("move", Draws, 7);
            yield return Line("shoe", Display, 11);
        }

        internal IEnumerable<string> Info() => null;
    }
}
