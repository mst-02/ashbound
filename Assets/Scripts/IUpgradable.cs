using UnityEngine;

public interface IUpgradable
{
    string GetUpgradePrompt();
    bool CanUpgrade();
    void TryUpgrade();
}
