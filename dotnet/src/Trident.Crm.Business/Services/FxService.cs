using Trident.Crm.Business.Common;
using Trident.Crm.Business.Pricing;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.Business.Services;

/// <summary>Takes and reads the FX snapshot that freezes exchange rates for a quote version.</summary>
public sealed class FxService(
    IEntityClock clock,
    IMasterRepository master,
    ICrudRepository<FxSnapshot> snapshots,
    ICrudRepository<FxSnapshotRate> snapshotRates)
{
    public async Task<long> TakeSnapshotAsync(long baseCurrencyId, long userId, CancellationToken ct = default)
    {
        var rates = await master.ListLatestFxRatesAsync(baseCurrencyId, clock.Today, ct);
        var snap = await snapshots.SaveAsync(new FxSnapshot
        {
            BaseCurrencyId = baseCurrencyId,
            RateSource = rates.Select(r => r.RateSource).Distinct().Count() == 1 ? rates[0].RateSource : "MIXED",
            TakenAt = clock.Now
        }, userId, ct);
        foreach (var r in rates)
        {
            await snapshotRates.SaveAsync(new FxSnapshotRate
            {
                FxSnapshotId = snap.FxSnapshotId!.Value,
                CurrencyId = r.FromCurrencyId,
                RateToBase = r.Rate,
                BufferPct = r.BufferPct
            }, userId, ct);
        }
        return snap.FxSnapshotId!.Value;
    }

    public async Task<FxTable> LoadAsync(long snapshotId, CancellationToken ct = default)
    {
        var snap = await snapshots.GetAsync(snapshotId, ct) ?? throw new NotFoundException($"FX snapshot {snapshotId} was not found.");
        var rates = await snapshotRates.ListAsync(snapshotId, ct: ct);
        return new FxTable(snap.BaseCurrencyId, rates.Select(r => (r.CurrencyId, r.RateToBase, r.BufferPct)));
    }
}
