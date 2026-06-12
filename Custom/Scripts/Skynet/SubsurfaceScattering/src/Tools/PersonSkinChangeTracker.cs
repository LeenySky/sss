using UnityEngine;
using System.Collections.Generic;
using MeshVR;

public partial class SkinSSS
{
    private class PersonSkinChangeTracker
    {
        internal delegate void SkinChangedHandler(Atom atom, string previousSkinName, string currentSkinName);

        private class Entry
        {
            public Atom atom;
            public string skinName;
            public bool initialized;
        }

        private readonly List<Entry> entries = new List<Entry>(4);
        private readonly SkinChangedHandler skinChangedHandler;

        internal PersonSkinChangeTracker(SkinChangedHandler handler)
        {
            skinChangedHandler = handler;
        }

        internal void Watch(Atom atom)
        {
            if (atom == null)
                return;

            Entry entry = FindEntry(atom);
            if (entry == null)
            {
                entry = new Entry();
                entry.atom = atom;
                entries.Add(entry);
            }

            if (!entry.initialized)
            {
                entry.skinName = ResolveSkinName(atom);
                entry.initialized = true;
            }
        }

        internal void Remove(Atom atom)
        {
            if (atom == null)
                return;

            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (entries[i] != null && entries[i].atom == atom)
                    entries.RemoveAt(i);
            }
        }

        internal void Clear()
        {
            entries.Clear();
        }

        internal void Poll()
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                Entry entry = entries[i];
                if (entry == null || entry.atom == null)
                {
                    entries.RemoveAt(i);
                    continue;
                }

                string currentSkinName = ResolveSkinName(entry.atom);
                if (!entry.initialized)
                {
                    entry.skinName = currentSkinName;
                    entry.initialized = true;
                    continue;
                }

                if (entry.skinName == currentSkinName)
                    continue;

                string previousSkinName = entry.skinName;
                entry.skinName = currentSkinName;
                if (skinChangedHandler != null)
                    skinChangedHandler(entry.atom, previousSkinName, currentSkinName);
            }
        }

        private Entry FindEntry(Atom atom)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null && entries[i].atom == atom)
                    return entries[i];
            }

            return null;
        }

        private string ResolveSkinName(Atom atom)
        {
            if (atom == null)
                return string.Empty;

            DAZCharacterSelector selector = atom.GetStorableByID("geometry") as DAZCharacterSelector;
            if (selector == null)
                selector = atom.GetComponentInChildren<DAZCharacterSelector>();

            if (selector == null || selector.selectedCharacter == null || selector.selectedCharacter.skin == null)
                return string.Empty;

            return selector.selectedCharacter.skin.name;
        }
    }

    private PersonSkinChangeTracker skinChangeTracker;

    partial void InitSkinChangeTracking()
    {
        skinChangeTracker = new PersonSkinChangeTracker(OnTrackedPersonSkinChanged);
    }

    partial void WatchPersonSkinSelection(Atom atom)
    {
        if (skinChangeTracker != null)
            skinChangeTracker.Watch(atom);
    }

    partial void RemovePersonSkinSelection(Atom atom)
    {
        if (skinChangeTracker != null)
            skinChangeTracker.Remove(atom);
    }

    partial void ClearPersonSkinSelections()
    {
        if (skinChangeTracker != null)
            skinChangeTracker.Clear();
    }

    partial void PollPersonSkinSelections()
    {
        if (skinChangeTracker != null)
            skinChangeTracker.Poll();
    }

    private void OnTrackedPersonSkinChanged(Atom atom, string previousSkinName, string currentSkinName)
    {
        PersonSkinTarget target = FindPersonTarget(atom);
        if (target == null)
            return;

        if (DebugNormal)
            SuperController.LogMessage("SkinSSS: Skin selection changed on " + target.atomKey + " from '" + FormatTrackedSkinName(previousSkinName) + "' to '" + FormatTrackedSkinName(currentSkinName) + "'; reapplying shaders.");

        StopPersonTargetApplyWhenReady(target);
        RestoreOriginalShaders(target);
        ResetPersonTargetSkinState(target);

        if (ApplyPersonTargetIgnoreState(target, true))
            PruneSkinSubdivisionCaches();

        if (target.selected && enableSSSJSON != null && enableSSSJSON.val)
        {
            if (assetsReady)
                StartPersonTargetApplyWhenReady(target);
            else
                QueueInitializationRecovery();
        }

        UpdateEffectState();
    }

    private string FormatTrackedSkinName(string skinName)
    {
        return string.IsNullOrEmpty(skinName) ? "<none>" : skinName;
    }

    private void ResetPersonTargetSkinState(PersonSkinTarget target)
    {
        if (target == null)
            return;

        target.skin = null;
        target.skinResolved = false;
        target.shadersApplied = false;
        target.nativeTessTextureCaptured = null;
        target.nativeTessTextureMaterials = null;
        target.nativeTessTextures = null;
        target.nativeTessTextureScales = null;
        target.nativeTessTextureOffsets = null;
    }
}