using System;

// User preferences, stored inside library.json
[Serializable]
public class AppSettings
{
    public int loanDays = 14;          // default loan period
    public float finePerDay = 0.5f;    // fine for every overdue day (0 = no fines)
    public int maxRenewals = 2;        // how many times a loan can be extended
    public int renewDays = 7;          // days added by one renewal
    public int maxLoansPerMember = 5;  // active loans allowed per member
    public bool darkMode = false;
}
