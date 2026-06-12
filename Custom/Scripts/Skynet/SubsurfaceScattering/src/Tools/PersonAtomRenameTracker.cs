using MeshVR;

public partial class SkinSSS
{
    private class PersonAtomRenameTracker
    {
        internal delegate void AtomRenamedHandler(string oldUid, string newUid);

        private readonly AtomRenamedHandler atomRenamedHandler;
        private bool registered;

        internal PersonAtomRenameTracker(AtomRenamedHandler handler)
        {
            atomRenamedHandler = handler;
        }

        internal void Register()
        {
            if (registered || SuperController.singleton == null)
                return;

            SuperController.singleton.onAtomUIDRenameHandlers += OnAtomUIDRename;
            registered = true;
        }

        internal void Unregister()
        {
            if (!registered)
                return;

            if (SuperController.singleton != null)
                SuperController.singleton.onAtomUIDRenameHandlers -= OnAtomUIDRename;

            registered = false;
        }

        private void OnAtomUIDRename(string oldUid, string newUid)
        {
            if (atomRenamedHandler != null)
                atomRenamedHandler(oldUid, newUid);
        }
    }

    private PersonAtomRenameTracker personAtomRenameTracker;

    partial void InitPersonAtomRenameTracking()
    {
        personAtomRenameTracker = new PersonAtomRenameTracker(OnTrackedPersonAtomRenamed);
    }

    partial void RegisterPersonAtomRenameTracking()
    {
        if (personAtomRenameTracker != null)
            personAtomRenameTracker.Register();
    }

    partial void UnregisterPersonAtomRenameTracking()
    {
        if (personAtomRenameTracker != null)
            personAtomRenameTracker.Unregister();
    }

    private void OnTrackedPersonAtomRenamed(string oldUid, string newUid)
    {
        if (!ShouldRefreshPersonTargetsForRename(oldUid, newUid))
            return;

        TransferSavedPersonSelectionOnRename(oldUid, newUid);
        RefreshPersonTargets();
        RefreshPersonTargetToggleLabels();

        if (DebugNormal)
            SuperController.LogMessage("SkinSSS: Person atom renamed from '" + FormatAtomUid(oldUid) + "' to '" + FormatAtomUid(newUid) + "'; refreshed Person atom list.");
    }

    private bool ShouldRefreshPersonTargetsForRename(string oldUid, string newUid)
    {
        if (!string.IsNullOrEmpty(oldUid) && FindPersonTargetByKey(oldUid) != null)
            return true;

        Atom renamedAtom = SuperController.singleton != null && !string.IsNullOrEmpty(newUid)
            ? SuperController.singleton.GetAtomByUid(newUid)
            : null;

        return IsPersonAtom(renamedAtom);
    }

    private void TransferSavedPersonSelectionOnRename(string oldUid, string newUid)
    {
        if (savedPersonSelections == null || string.IsNullOrEmpty(oldUid) || string.IsNullOrEmpty(newUid) || oldUid == newUid)
            return;

        bool selected;
        if (!savedPersonSelections.TryGetValue(oldUid, out selected))
            return;

        savedPersonSelections.Remove(oldUid);
        savedPersonSelections[newUid] = selected;
    }

    private string FormatAtomUid(string uid)
    {
        return string.IsNullOrEmpty(uid) ? "<none>" : uid;
    }
}