
using Template.Domain.Entities;

namespace Templete.Domain.Entities
{
    public class User : IdentityUser<int>
    {
        public string Name { get; set; } = null!;
        public override string? Email { get => base.Email; set => base.Email = value; }
        public override string? UserName { get => base.UserName; set => base.UserName = value; }
        public override string? PhoneNumber { get => base.PhoneNumber; set => base.PhoneNumber = value; }
        public virtual string? DeviceToken { get; set; }

        public string LastAction { get; set; } = null!;
        public int? CreatedUserId { get; set; }
        public User? CreatedBy { get; set; }
        public DateTime CreateDate { get; set; }

        public int? ModifiedUserId { get; set; }
        public User? ModifiedUser { get; set; }
        public DateTime? ModifiedDate { get; set; }

      

        public void SetDeleted(int? currentUser)
        {
            if (currentUser != null && currentUser != 0)
                ModifiedUserId = currentUser;
            LastAction = LastActionName.Delete;
            ModifiedDate = DateTime.UtcNow;
        }
        public void SetLastUpdatedOn(int? currentUser)
        {
            if (currentUser != null && currentUser != 0)
                ModifiedUserId = currentUser;
            LastAction = LastActionName.Update;
            ModifiedDate = DateTime.UtcNow;
        }
        public void SetCreatedOn(int? currentUser)
        {
            if (currentUser != null && currentUser != 0)
                CreatedUserId = currentUser;
            LastAction = LastActionName.Insert;
            CreateDate = DateTime.UtcNow;

        }

        public List<RefreshToken>? RefreshTokens { get; set; } = [];
        public ICollection<UserRole> UserRoles { get; set; } = [];
    }
}
