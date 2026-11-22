using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nile
{
    [Serializable]
    public sealed class ResourceBalance
    {
        public ResourceType type;
        public long amount;
        public long capacity;
        public double productionPerHour;
        public double productionRemainder;
    }

    /// <summary>Save-friendly resource ledger. All spending is atomic; no partial deductions occur.</summary>
    [Serializable]
    public sealed class ResourceWallet
    {
        [SerializeField] private List<ResourceBalance> balances = new List<ResourceBalance>();
        public event Action Changed;

        public ResourceWallet()
        {
            EnsureRows();
            SetDefaults();
        }

        public long Get(ResourceType type) { return Balance(type).amount; }
        public long Capacity(ResourceType type) { return Balance(type).capacity; }
        public double ProductionPerHour(ResourceType type) { return Balance(type).productionPerHour; }

        public void SetAmount(ResourceType type, long value)
        {
            var row = Balance(type);
            row.amount = Math.Max(0, Math.Min(value, row.capacity));
            Notify();
        }

        public void SetCapacity(ResourceType type, long value)
        {
            var row = Balance(type);
            row.capacity = Math.Max(0, value);
            row.amount = Math.Min(row.amount, row.capacity);
            Notify();
        }

        public void SetProduction(ResourceType type, double perHour)
        {
            Balance(type).productionPerHour = Math.Max(0, perHour);
            Notify();
        }

        public bool CanAfford(IList<ResourceAmount> costs)
        {
            if (costs == null) return true;
            for (int i = 0; i < costs.Count; i++)
            {
                ResourceAmount cost = costs[i];
                if (cost == null || SeenTypeBefore(costs, i, cost.type)) continue;
                if (SumCost(costs, cost.type) > Get(cost.type)) return false;
            }
            return true;
        }

        public bool TrySpend(IList<ResourceAmount> costs)
        {
            if (!CanAfford(costs)) return false;
            if (costs != null)
                for (int i = 0; i < costs.Count; i++)
                    if (costs[i] != null && !SeenTypeBefore(costs, i, costs[i].type))
                        Balance(costs[i].type).amount -= SumCost(costs, costs[i].type);
            Notify();
            return true;
        }

        public long Add(ResourceType type, long amount)
        {
            ResourceBalance row = Balance(type);
            long before = row.amount;
            if (amount > 0) row.amount = Math.Min(row.capacity, SaturatingAdd(row.amount, amount));
            else if (amount < 0) row.amount = amount <= -row.amount ? 0 : row.amount + amount;
            Notify();
            return row.amount - before;
        }

        public void ApplyOfflineProduction(double seconds)
        {
            if (seconds <= 0) return;
            EnsureRows();
            bool changed = false;
            foreach (ResourceBalance row in balances)
            {
                double produced = row.productionPerHour * Math.Min(seconds, 7 * 24 * 3600) / 3600.0 + row.productionRemainder;
                long whole = produced >= long.MaxValue ? long.MaxValue : (long)produced;
                row.productionRemainder = whole == long.MaxValue ? 0 : produced - whole;
                if (whole > 0)
                {
                    long before = row.amount;
                    row.amount = Math.Min(row.capacity, SaturatingAdd(row.amount, whole));
                    changed |= row.amount != before;
                }
            }
            if (changed) Notify();
        }

        public List<ResourceAmount> Snapshot()
        {
            var result = new List<ResourceAmount>();
            foreach (ResourceBalance row in balances) result.Add(new ResourceAmount(row.type, row.amount));
            return result;
        }

        public void Restore(List<ResourceAmount> saved)
        {
            EnsureRows();
            if (saved != null)
                for (int i = 0; i < saved.Count; i++)
                    if (saved[i] != null) SetAmount(saved[i].type, saved[i].amount);
        }

        public void SetDefaults()
        {
            EnsureRows();
            Balance(ResourceType.Grain).amount = 50000;
            Balance(ResourceType.PalmWood).amount = 35000;
            Balance(ResourceType.Bronze).amount = 0;
            Balance(ResourceType.Lapis).amount = 100;
            foreach (ResourceBalance row in balances)
            {
                row.capacity = 500000;
                row.productionPerHour = 0;
                row.productionRemainder = 0;
            }
        }

        private static bool SeenTypeBefore(IList<ResourceAmount> costs, int index, ResourceType type)
        {
            for (int i = 0; i < index; i++)
                if (costs[i] != null && costs[i].type == type) return true;
            return false;
        }

        private static long SumCost(IList<ResourceAmount> costs, ResourceType type)
        {
            long total = 0;
            for (int i = 0; i < costs.Count; i++)
            {
                ResourceAmount cost = costs[i];
                if (cost == null || cost.type != type || cost.amount <= 0) continue;
                total = SaturatingAdd(total, cost.amount);
            }
            return total;
        }

        private ResourceBalance Balance(ResourceType type)
        {
            EnsureRows();
            for (int i = 0; i < balances.Count; i++) if (balances[i].type == type) return balances[i];
            var created = new ResourceBalance { type = type, capacity = 500000 };
            balances.Add(created);
            return created;
        }

        private void EnsureRows()
        {
            if (balances == null) balances = new List<ResourceBalance>();
            for (int i = 0; i <= (int)ResourceType.Lapis; i++)
            {
                ResourceType type = (ResourceType)i;
                bool found = false;
                for (int j = 0; j < balances.Count; j++) if (balances[j] != null && balances[j].type == type) { found = true; break; }
                if (!found) balances.Add(new ResourceBalance { type = type, amount = 0, capacity = 500000 });
            }
        }

        private static long SaturatingAdd(long a, long b)
        {
            if (b > 0 && a > long.MaxValue - b) return long.MaxValue;
            return a + b;
        }

        private void Notify() { if (Changed != null) Changed(); }
    }
}
