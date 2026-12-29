using MessagePack;
using PokemonRedRL.Utils.Enums;

namespace PokemonRedRL.Models.Experience;

public sealed record VisualObservationSnapshot(
    byte[] Frames,
    byte[] ActionHistory,
    byte ActionValidityMask);

[MessagePackObject]
public sealed class VisualExperienceV1
{
    [Key(0)]
    public byte SchemaVersion { get; set; } = 1;

    [Key(1)]
    public byte ObservationVersion { get; set; } = 1;

    [Key(2)]
    public byte ActionSetVersion { get; set; } = 1;

    [Key(3)]
    public RewardContractVersion RewardContractVersion { get; set; } = RewardContractVersion.DisabledZero;

    [Key(4)]
    public byte[] StateFrames { get; set; } = [];

    [Key(5)]
    public byte[] NextFrame { get; set; } = [];

    [Key(6)]
    public byte[] ActionHistory { get; set; } = [];

    [Key(7)]
    public byte ActionValidityMask { get; set; }

    [Key(8)]
    public ActionType Action { get; set; }

    [Key(9)]
    public float Reward { get; set; }

    [Key(10)]
    public bool Done { get; set; }

    [Key(11)]
    public float Priority { get; set; } = 1f;

    [IgnoreMember]
    [System.Text.Json.Serialization.JsonIgnore]
    public string StreamId { get; set; } = string.Empty;
}

public static class VisualExperiencePolicy
{
    public const int FrameSize = 84 * 84;
    public const int FrameCount = 4;
    public const int ActionCount = 6;

    public static bool IsEligible(VisualExperienceV1? experience)
    {
        if (experience is null || experience.SchemaVersion != 1 || experience.ObservationVersion != 1 ||
            experience.ActionSetVersion != 1 ||
            experience.RewardContractVersion != RewardContractVersion.DisabledZero ||
            experience.Reward != 0f || experience.Done ||
            experience.StateFrames is null || experience.StateFrames.Length != FrameCount * FrameSize ||
            experience.NextFrame is null || experience.NextFrame.Length != FrameSize ||
            experience.ActionHistory is null || experience.ActionHistory.Length != FrameCount ||
            (experience.ActionValidityMask & 0b1111_0000) != 0 ||
            (experience.ActionValidityMask & (experience.ActionValidityMask + 1)) != 0 ||
            (uint)experience.Action >= ActionCount ||
            !float.IsFinite(experience.Priority) || experience.Priority <= 0f)
            return false;

        for (var index = 0; index < FrameCount; index++)
        {
            var valid = (experience.ActionValidityMask & (1 << index)) != 0;
            if (valid && experience.ActionHistory[index] >= ActionCount)
                return false;
            if (!valid && experience.ActionHistory[index] != 0)
                return false;
        }

        return true;
    }

    public static VisualObservationSnapshot CreateNextObservation(VisualExperienceV1 experience)
    {
        EnsureEligible([experience]);
        var frames = new byte[FrameCount * FrameSize];
        Array.Copy(experience.StateFrames, FrameSize, frames, 0, (FrameCount - 1) * FrameSize);
        experience.NextFrame.CopyTo(frames, (FrameCount - 1) * FrameSize);

        var actions = (byte[])experience.ActionHistory.Clone();
        var mask = experience.ActionValidityMask;
        var validCount = 0;
        while (validCount < FrameCount && (mask & (1 << validCount)) != 0)
            validCount++;
        if (validCount < FrameCount)
        {
            actions[validCount] = (byte)experience.Action;
            mask |= (byte)(1 << validCount);
        }
        else
        {
            Array.Copy(actions, 1, actions, 0, FrameCount - 1);
            actions[^1] = (byte)experience.Action;
        }

        return new VisualObservationSnapshot(frames, actions, mask);
    }

    public static void EnsureEligible(IEnumerable<VisualExperienceV1> experiences)
    {
        if (experiences.Any(experience => !IsEligible(experience)))
            throw new InvalidDataException("Training batch contains an unknown or unsupported visual experience contract.");
    }
}
