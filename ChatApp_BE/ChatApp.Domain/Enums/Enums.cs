namespace ChatApp.Domain.Enums
{
    public enum SystemRole
    {
        Admin,
        Member
    }

    public enum ConversationRole
    {
        Admin,
        Owner,
        Member
    }

    public enum MessageType
    {
        Text,
        Image,
        File,
        Video,
        System
    }
}