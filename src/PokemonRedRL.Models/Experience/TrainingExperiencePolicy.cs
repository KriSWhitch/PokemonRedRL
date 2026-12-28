namespace PokemonRedRL.Models.Experience;

public static class TrainingExperiencePolicy
{
    public static bool IsEligible(ModelExperience experience) =>
        experience.RewardContractVersion == RewardContractVersion.DisabledZero
        && experience.Reward == 0f
        && !experience.Done;

    public static List<ModelExperience> FilterForTraining(IEnumerable<ModelExperience> experiences) =>
        experiences.Where(IsEligible).ToList();

    public static void EnsureEligible(IEnumerable<ModelExperience> experiences)
    {
        if (experiences.Any(experience => !IsEligible(experience)))
            throw new InvalidDataException("Training batch contains an unknown or unsupported reward contract.");
    }
}
