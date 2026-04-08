namespace LegacyRenewalApp;

public class DiscountCalculator
{
    private string _notes = string.Empty;
    public (decimal discountAmount,string notes) calculateDiscount(Customer customer, SubscriptionPlan plan, int seatCount, bool useLoyaltyPoints, decimal baseAmount)
    {
            _notes = "";
            decimal segmentDiscount = calculateSegmentDiscount(customer, baseAmount, plan);
            decimal loyaltyDiscount = calculateLoyaltyDiscount(customer, baseAmount);
            decimal seatDiscount = calculateSeatDiscount(seatCount, baseAmount);
            decimal pointsDiscount = calculatePointsDiscount(useLoyaltyPoints, customer);
            
            return ((segmentDiscount + loyaltyDiscount + seatDiscount + pointsDiscount), _notes);
        }
    private decimal calculateSeatDiscount(int seatCount, decimal baseAmount)
    {
        decimal discountAmount = 0m;
        if (seatCount >= 50)
        {
            discountAmount += baseAmount * 0.12m;
            _notes += "large team discount; ";
        }
        else if (seatCount >= 20)
        {
            discountAmount += baseAmount * 0.08m;
            _notes += "medium team discount; ";
        }
        else if (seatCount >= 10)
        {
            discountAmount += baseAmount * 0.04m;
            _notes += "small team discount; ";
        } 
        return discountAmount;
    }
    private decimal calculateSegmentDiscount(Customer customer, decimal baseAmount, SubscriptionPlan plan)
    {
        decimal discountAmount = 0m;
        if (customer.Segment == "Silver")
        {
            discountAmount += baseAmount * 0.05m;
            _notes += "silver discount; ";
        }
        else if (customer.Segment == "Gold")
        {
            discountAmount += baseAmount * 0.10m;
            _notes += "gold discount; ";
        }
        else if (customer.Segment == "Platinum")
        {
            discountAmount += baseAmount * 0.15m;
            _notes += "platinum discount; ";
        }
        else if (customer.Segment == "Education" && plan.IsEducationEligible)
        {
            discountAmount += baseAmount * 0.20m;
            _notes += "education discount; ";
        }
        return discountAmount;
    }
    private decimal calculateLoyaltyDiscount(Customer customer, decimal baseAmount)
    {
        decimal discountAmount = 0m;
        if (customer.YearsWithCompany >= 5)
        {
            discountAmount += baseAmount * 0.07m;
            _notes += "long-term loyalty discount; ";
        }
        else if (customer.YearsWithCompany >= 2)
        {
            discountAmount += baseAmount * 0.03m;
            _notes += "basic loyalty discount; ";
        }
        return discountAmount;
    }
    private decimal calculatePointsDiscount(bool useLoyaltyPoints, Customer customer)
    {
        decimal discountAmount = 0m;
        if (useLoyaltyPoints && customer.LoyaltyPoints > 0)
        {
            int pointsToUse = customer.LoyaltyPoints > 200 ? 200 : customer.LoyaltyPoints;
            discountAmount += pointsToUse;
            _notes += $"loyalty points used: {pointsToUse}; ";
        } 
        return  discountAmount;
    }
}