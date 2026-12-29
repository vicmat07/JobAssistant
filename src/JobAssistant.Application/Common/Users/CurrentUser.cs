namespace JobAssistant.Application.Common.Users;

/// <summary>
/// The user whose data the current request or background task works with. Until it is set, no data is visible.
/// </summary>
public class CurrentUser
{
    public Guid? Id { get; private set; }

    /// <summary>Can only be set once, so that one request or task never mixes the data of two users.</summary>
    public void ActAs(Guid userId)
    {
        if (Id is not null && Id != userId)
            throw new InvalidOperationException("This scope already works for another user.");

        Id = userId;
    }
}
