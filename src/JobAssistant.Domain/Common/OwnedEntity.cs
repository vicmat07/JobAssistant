namespace JobAssistant.Domain.Common;

/// <summary>Something that belongs to one user. Nobody else can see or change it.</summary>
public abstract class OwnedEntity
{
    public Guid OwnerId { get; private set; }

    public void AssignTo(Guid ownerId)
    {
        if (OwnerId != Guid.Empty && OwnerId != ownerId)
            throw new InvalidOperationException("This already belongs to another user.");

        OwnerId = ownerId;
    }
}
