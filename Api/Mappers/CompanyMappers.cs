using Api.DTOs;
using Api.Models;

namespace Api.Mappers
{
    public static class CompanyMappers
    {
        public static Company ToEntity(this CompanyDto dto)
        {
            return new Company
            {
                Id = dto.Id,
                Name = dto.Name,
                AddedDate = DateOnly.FromDateTime(DateTime.UtcNow),
                LastUpdated = DateTime.UtcNow
            };
        }

        public static CompanyDto ToDto(this Company entity)
        {
            return new CompanyDto
            {
                Id = entity.Id,
                Name = entity.Name,
            };
        }

        public static void UpdateFromDto(this Company entity, CompanyDto dto)
        {
            entity.Name = dto.Name;
            entity.LastUpdated = DateTime.UtcNow;
        }
    }
}