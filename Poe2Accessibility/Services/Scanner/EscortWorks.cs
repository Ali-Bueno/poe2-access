namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     Story objects a companion works and the player cannot: the Halani Gates' cranks, which Asala turns
    ///     (docs/research/quest-goals.md, "A mechanism the escort works"). Pure.
    /// </summary>
    public sealed class EscortWorks
    {
        /// <summary>About a screen, where the companion's ring stops reaching: farther, the player has lost her.</summary>
        public const float FarWorld = DeployedObjects.RangeWorld;

        /// <summary>Within this she is with the player again, so a later parting is news once more.</summary>
        public const float NearWorld = FarWorld / 2;

        /// <summary>Each worked object's file and its worker's (the worker's `.ot` moves her onto the object to push it).</summary>
        private static readonly (string Work, string Worker)[] Known =
        {
            ("Metadata/QuestObjects/Four_Act2/Gates_Switch", "Metadata/Monsters/NPC/MarakethMatriarchGate"),
            ("Metadata/QuestObjects/Four_Act2/Gates_Switch2", "Metadata/Monsters/NPC/MarakethMatriarchGate"),
        };

        private readonly object gate = new();
        private readonly HashSet<uint> works = new();
        private uint? worker;
        private bool parted;

        public static bool IsWork(string path) => Known.Any(known => known.Work.Equals(File(path), StringComparison.OrdinalIgnoreCase));

        public static bool IsWorker(string path) => Known.Any(known => known.Worker.Equals(File(path), StringComparison.OrdinalIgnoreCase));

        /// <summary>The worker met in this area, if any.</summary>
        public uint? Worker
        {
            get
            {
                lock (this.gate)
                {
                    return this.worker;
                }
            }
        }

        /// <summary>Whether an object of this area is still to be worked.</summary>
        public bool AnyLeft
        {
            get
            {
                lock (this.gate)
                {
                    return this.works.Count > 0;
                }
            }
        }

        public void NoteWork(uint id)
        {
            lock (this.gate)
            {
                this.works.Add(id);
            }
        }

        /// <summary>The object is worked: nothing left to bring the worker to.</summary>
        public void Forget(uint id)
        {
            lock (this.gate)
            {
                this.works.Remove(id);
            }
        }

        public void NoteWorker(uint id)
        {
            lock (this.gate)
            {
                this.worker = id;
            }
        }

        public bool IsWork(uint id)
        {
            lock (this.gate)
            {
                return this.works.Contains(id);
            }
        }

        /// <summary>Whether the worker has just gone out of the player's reach (world units between them): true once per parting.</summary>
        public bool Parted(float away)
        {
            lock (this.gate)
            {
                if (away <= NearWorld)
                {
                    this.parted = false;
                    return false;
                }

                if (away <= FarWorld || this.parted)
                {
                    return false;
                }

                this.parted = true;
                return true;
            }
        }

        /// <summary>A new area: its ids are other entities.</summary>
        public void Clear()
        {
            lock (this.gate)
            {
                this.works.Clear();
                this.worker = null;
                this.parted = false;
            }
        }

        /// <summary>A monster's path carries its level after an at sign ("…Gate@20").</summary>
        private static string File(string path) => path.IndexOf('@') is >= 0 and var at ? path[..at] : path;
    }
}
