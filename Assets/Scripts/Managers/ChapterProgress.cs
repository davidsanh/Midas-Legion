using System;
using System.Collections.Generic;
using UnityEngine;

public static class ChapterProgress
{
    private const string PreferenceKey = "MidasLegion.ChapterProgress.v2";
    private const string LegacyKey = "MidasLegion.ChapterProgress.v1";
    public static event Action CompletionChanged;
    // Only a victory earned this session should move the camera on menu entry.
    private static readonly HashSet<(int chapter, int part)> pendingReveals = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void BeginSession() => pendingReveals.Clear();

    [Serializable]
    private sealed class SaveData
    {
        public int currentChapter = -1;
        public int currentPart = -1;
        public List<ChapterRecord> chapters = new List<ChapterRecord>();
    }

    [Serializable]
    private sealed class ChapterRecord
    {
        public int chapterNumber;
        public List<int> completedParts = new List<int>();
    }

    public static int GetCompletedLevelCount(int chapterNumber)
    {
        var chapter = Load().chapters.Find(record => record.chapterNumber == chapterNumber);
        return chapter?.completedParts.Count ?? 0;
    }

    public static bool IsCompleted(int chapterNumber, int partNumber, out bool pending)
    {
        var chapter = Load().chapters.Find(c => c.chapterNumber == chapterNumber);
        pending = pendingReveals.Contains((chapterNumber, partNumber));
        return chapter?.completedParts.Contains(partNumber) == true;
    }

#if UNITY_EDITOR
    public enum TestState { Default = 0, Completed = 1, Locked = 2, Unlocked = 3, Incomplete = 4 }

    private static string TestKey(int chapter, int part) => $"MidasLegion.TestAccess.{chapter}.{part}";

    public static TestState GetTestState(int chapter, int part) =>
        (TestState)PlayerPrefs.GetInt(TestKey(chapter, part));

    // Explicit test states persist until changed, even when a prerequisite is completed.

    public static void SetTestState(int chapterNumber, int partNumber, TestState state)
    {
        var progress = Load();
        ApplyTestState(progress, chapterNumber, partNumber, state);
        Save(progress);
        CompletionChanged?.Invoke();
    }

    public static void SetAllTestStates(ChapterBorder[] borders, TestState state)
    {
        var progress = Load();
        foreach (var border in borders)
            ApplyTestState(progress, border.chapterNumber, border.chapterPartNumber, state);
        Save(progress);
        CompletionChanged?.Invoke();
    }

    private static void ApplyTestState(SaveData progress, int chapterNumber, int partNumber,
        TestState state)
    {
        if (chapterNumber < 0 || partNumber < 0) return;
        string key = TestKey(chapterNumber, partNumber);
        if (state == TestState.Locked || state == TestState.Unlocked || state == TestState.Incomplete)
            PlayerPrefs.SetInt(key, (int)state);
        else
            PlayerPrefs.DeleteKey(key);

        pendingReveals.Remove((chapterNumber, partNumber));
        var chapter = progress.chapters.Find(c => c.chapterNumber == chapterNumber);
        if (state == TestState.Completed)
        {
            if (chapter == null)
            {
                chapter = new ChapterRecord { chapterNumber = chapterNumber };
                progress.chapters.Add(chapter);
            }
            if (!chapter.completedParts.Contains(partNumber)) chapter.completedParts.Add(partNumber);
        }
        else if (state != TestState.Default)
            chapter?.completedParts.Remove(partNumber);
    }
#endif

    public static void FinishReveal(int chapterNumber, int partNumber)
    {
        pendingReveals.Remove((chapterNumber, partNumber));
    }

    public static void RecordCurrentLevel(int chapterNumber, int partNumber)
    {
        var progress = Load();
        if (progress.currentChapter == chapterNumber && progress.currentPart == partNumber)
            return;

        progress.currentChapter = chapterNumber;
        progress.currentPart = partNumber;
        Save(progress);
    }

    public static void RecordCompletedLevel(int chapterNumber, int partNumber)
    {
        var progress = Load();
        var chapter = progress.chapters.Find(record => record.chapterNumber == chapterNumber);
        if (chapter == null)
        {
            chapter = new ChapterRecord { chapterNumber = chapterNumber };
            progress.chapters.Add(chapter);
        }

        if (chapter.completedParts.Contains(partNumber))
            return;

        chapter.completedParts.Add(partNumber);
        pendingReveals.Add((chapterNumber, partNumber));
        Save(progress);
        CompletionChanged?.Invoke();
    }

    private static SaveData Load()
    {
        var progress = new SaveData();
        bool legacy = !PlayerPrefs.HasKey(PreferenceKey);
        string json = PlayerPrefs.GetString(legacy ? LegacyKey : PreferenceKey);
        if (string.IsNullOrEmpty(json))
            return progress;

        try
        {
            JsonUtility.FromJsonOverwrite(json, progress);
            if (legacy)
            {
                // Insert the tutorial before Cimmerians without transferring its victories.
                foreach (var chapter in progress.chapters)
                    if (chapter.chapterNumber >= 0) chapter.chapterNumber++;
                if (progress.currentChapter >= 0) progress.currentChapter++;
                Save(progress);
            }
            return progress;
        }
        catch (ArgumentException)
        {
            Debug.LogWarning("Chapter progress could not be read.");
            return new SaveData();
        }
    }

    private static void Save(SaveData progress)
    {
        PlayerPrefs.SetString(PreferenceKey, JsonUtility.ToJson(progress));
        PlayerPrefs.Save();
    }
}
