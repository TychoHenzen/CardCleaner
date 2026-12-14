using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Tests.TestUtilities;
using Saveable;

namespace CardCleaner.Tests.Features.Shop.Staff;

/// <summary>The hired roster through the staff service's save and load, and the warnings of a bad save.</summary>
[TestSuite]
[RequireGodotRuntime]
public class StaffServiceSaveTest : StaffServiceTestBase
{
    [TestCase]
    public void Save_Load_round_trips_the_hired_set()
    {
        _staff.Hire(CashierId);
        var save = new NodeSave();
        _staff.Save(save);

        var reloaded = NewStaffService();
        reloaded.Load(save);

        AssertBool(reloaded.IsHired(CashierId)).IsTrue();
        AssertThat(reloaded.HiredRoles.Count).IsEqual(1);
        AssertThat(_money.Balance).IsEqual(StartingBalance - CashierFee);
    }

    [TestCase]
    public void Load_with_unknown_and_duplicate_ids_keeps_valid_ones()
    {
        var save = new NodeSave();
        save.SetOrAddProperty("hired", @"[""cashier"",""ghost"",""cashier""]");

        var warnings = LoadAndCountWarnings(save);

        AssertBool(_staff.IsHired(CashierId)).IsTrue();
        AssertThat(_staff.HiredRoles.Count).IsEqual(1);
        AssertThat(warnings).IsEqual(1);
    }

    // An entry that is there but cannot be read fails the load, so the slot is not written over it (#704).
    [TestCase]
    public void Load_with_unreadable_json_fails_the_load_and_changes_nothing()
    {
        _staff.Hire(CashierId);
        var save = new NodeSave();
        save.SetOrAddProperty("hired", "not json");

        AssertThrown(() => _staff.Load(save)).IsInstanceOf<FormatException>();

        AssertBool(_staff.IsHired(CashierId)).IsTrue();
    }

    [TestCase]
    public void Load_with_a_non_string_hired_value_fails_the_load_and_changes_nothing()
    {
        _staff.Hire(CashierId);
        // A hand-edited save may hold the list itself, not the string that Save writes.
        var save = new NodeSave();
        save.SetOrAddProperty("hired", new List<string> { CashierId });

        AssertThrown(() => _staff.Load(save)).IsInstanceOf<FormatException>();

        AssertBool(_staff.IsHired(CashierId)).IsTrue();
    }

    // Loads the save with a recording log installed, and returns how many warnings the load logged.
    private int LoadAndCountWarnings(NodeSave save)
    {
        var log = new RecordingLog();
        var previous = ILog.Sink;
        ILog.Sink = log;
        try
        {
            _staff.Load(save);
        }
        finally
        {
            ILog.Sink = previous;
        }

        return log.Warnings.Count;
    }
}
