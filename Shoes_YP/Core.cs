using System.Linq;

namespace Shoes_YP
{
    internal class Core
    {
        public static YP_shoesEntities Context = new YP_shoesEntities();
        public static User CurrentUser { get; set; }
        public static bool IsGuest { get; set; }
        public static bool IsEditWindowOpen { get; set; }
        public static string CurrentRole => CurrentUser == null ? null : Context.Role.FirstOrDefault(r => r.RoleID == CurrentUser.RoleID)?.RoleName;
        public static void Logout() { CurrentUser = null; IsGuest = false; }
    }
}