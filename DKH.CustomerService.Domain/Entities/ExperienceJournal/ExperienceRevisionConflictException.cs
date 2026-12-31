namespace DKH.CustomerService.Domain.Entities.ExperienceJournal;

public sealed class ExperienceRevisionConflictException() : InvalidOperationException("The saved experience revision has changed.");
