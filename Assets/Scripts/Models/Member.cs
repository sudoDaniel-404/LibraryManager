using System;
using System.Globalization;

[Serializable]
public class Member
{
    public string id;
    public string fullName;
    public string phone;
    public string email;
    public string joinDate;   // yyyy-MM-dd

    public Member() { }

    public Member(string fullName, string phone, string email = "")
    {
        id = Guid.NewGuid().ToString();
        this.fullName = fullName;
        this.phone = phone;
        this.email = email ?? "";
        joinDate = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
