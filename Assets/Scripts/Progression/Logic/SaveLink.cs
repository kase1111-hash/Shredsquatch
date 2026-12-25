using System;
using System.Collections.Generic;

namespace Shredsquatch.Progression
{
    /// <summary>
    /// What a device that is linked to an account remembers beside the player's progress: who it is, and which
    /// part of the totals the game shows was counted here. The game goes on adding to its totals and knows
    /// nothing of this; what they have grown by since they were last looked at (Shown) is this device's
    /// (Advance). Nothing is ever taken away from a device, so a count can be sent, lost, sent again or come
    /// back late and still be counted once.
    /// It is saved in the same PlayerPrefs file and the same moment as the totals it speaks of, so the two
    /// cannot come apart: a browser that forgets one has forgotten both, and starts as a new device with
    /// nothing. If this alone were unreadable, Recover makes it again without counting anything twice.
    /// </summary>
    [Serializable]
    public sealed class SaveLink
    {
        /// <summary>This device. Made up here, never taken from the account.</summary>
        public string Id = string.Empty;

        /// <summary>Every device's counts as far as this one knows, its own among them.</summary>
        public List<DeviceCounts> Devices = new List<DeviceCounts>();

        /// <summary>The game's totals when they were last looked at; Bike, whether it was owned then.</summary>
        public DeviceCounts Shown = new DeviceCounts();

        /// <summary>The looks as they are sent, when they were picked, and what this device's own said then.</summary>
        public long LooksStamp;
        public string Looks = string.Empty;
        public string LooksShown = string.Empty;

        /// <summary>
        /// A device that was never linked: everything it has is its own. Two of them with a save each come to the
        /// sum of the two.
        /// </summary>
        public static SaveLink First(string id) => new SaveLink { Id = id };

        /// <summary>
        /// A device that was linked (its id is known) but has lost the rest. Its totals hold the others' counts
        /// too, and nothing says how much: so what the account has of the others is taken off, and it has no less
        /// than the account says. What it had not sent yet can come out short, but nothing counts twice.
        /// </summary>
        public static SaveLink Recover(string id, SaveFile account, DeviceCounts now)
        {
            var link = new SaveLink { Id = id };
            DeviceCounts mine = new DeviceCounts();
            int bikes = 0;
            foreach (DeviceCounts device in account?.Devices ?? new List<DeviceCounts>())
            {
                if (device.Id == id)
                {
                    mine = device;
                    continue;
                }
                link.Devices.Add(device.Copy());
                if (device.Bike) bikes++;
            }

            DeviceCounts others = DeviceCounts.Sum(link.Devices);
            bool bike = mine.Bike || (now.Bike && bikes == 0);
            // A second bike gave its price back, so that much more was paid here than the totals show
            if (bike && bikes > 0) others.Paid -= Core.BikeShopRules.Price;
            DeviceCounts own = DeviceCounts.Each(mine, DeviceCounts.Each(now, others, (all, theirs) => all - theirs), Math.Max);
            own.Id = id;
            own.Bike = bike;
            link.Devices.Add(own);
            link.Shown = now;
            return link;
        }

        /// <summary>
        /// The game has gone on: what its totals grew by is this device's, and looks that have changed are from
        /// now. A total that fell was lost (a damaged save starts again from 0), so all of it is new. True when
        /// anything changed.
        /// </summary>
        /// <param name="utcTicks">Now. A clock that is behind the last change anywhere counts as just after it.</param>
        public bool Advance(DeviceCounts now, string looks, long utcTicks)
        {
            bool changed = false;
            if (!now.Same(Shown))
            {
                DeviceCounts grown = DeviceCounts.Each(now, Shown, (n, was) => n >= was ? n - was : n);
                int at = Devices.FindIndex(device => device.Id == Id);
                DeviceCounts before = at >= 0 ? Devices[at] : new DeviceCounts { Id = Id };
                DeviceCounts own = DeviceCounts.Each(before, grown, (a, b) => a + b);
                own.Id = Id;
                own.Bike = before.Bike || (now.Bike && !Shown.Bike);
                if (at >= 0) Devices[at] = own;
                else Devices.Add(own);
                Shown = now;
                changed = true;
            }

            if (!string.Equals(looks, LooksShown, StringComparison.Ordinal))
            {
                Looks = looks;
                LooksShown = looks;
                LooksStamp = Math.Max(utcTicks, LooksStamp + 1);
                changed = true;
            }
            return changed;
        }

        /// <summary>The game's totals come from these devices now, and read like this; the looks were laid and read like that.</summary>
        public void Take(SaveFile merged, DeviceCounts shown, string looksShown)
        {
            Devices = new List<DeviceCounts>();
            foreach (DeviceCounts device in merged.Devices) Devices.Add(device.Copy());
            Shown = shown;
            LooksStamp = merged.LooksStamp;
            Looks = merged.Looks;
            LooksShown = looksShown;
        }
    }
}
