namespace Api.Models
{
    // Marker interface: entities implementing this get automatic audit logging
    // via the SaveChangesAsync override in VesselDbContext
    public interface IAuditable
    {
    }
}