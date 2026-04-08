using System;

namespace LegacyRenewalApp
{
    public class SubscriptionRenewalService
    {
        private readonly IBillingGateway _billingGateway;
        private readonly RenewalValidator _validator;
        private readonly DiscountCalculator _discountCalculator;
        private readonly CustomerRepository _customerRepository;
        private readonly SubscriptionPlanRepository _planRepository;
        public SubscriptionRenewalService()
        {
            _billingGateway = new BillingGatewayAdapter();
            _validator = new RenewalValidator();
            _discountCalculator = new DiscountCalculator();
            
            _customerRepository = new CustomerRepository();
            _planRepository = new SubscriptionPlanRepository();
        }
        private string _notes = string.Empty;
        
        
        public RenewalInvoice CreateRenewalInvoice(
            int customerId,
            string planCode,
            int seatCount,
            string paymentMethod,
            bool includePremiumSupport,
            bool useLoyaltyPoints)
        {
            _validator.validate(customerId, planCode, seatCount, paymentMethod);

            string normalizedPlanCode = normalize(planCode);
            string normalizedPaymentMethod = normalize(paymentMethod);
            
            var customer = getCustomer(customerId);
            var plan = getPlan(normalizedPlanCode);
            _notes = string.Empty;
            
            decimal baseAmount = calculateBaseAmount(plan, seatCount);
            decimal discountAmount = calculateDiscount(customer, plan, seatCount, useLoyaltyPoints, baseAmount);

            decimal subtotalAfterDiscount = calculateSubtotalAfterDiscount(baseAmount, discountAmount);
            
            decimal supportFee = calculateSupportFee(includePremiumSupport, normalizedPlanCode);
            decimal paymentFee = calculatePaymentFee(normalizedPaymentMethod, subtotalAfterDiscount, supportFee);
                
            
            decimal taxRate = calculateTaxRate(customer);
            decimal taxBase = subtotalAfterDiscount + supportFee + paymentFee;
            decimal taxAmount = taxBase * taxRate;
            decimal finalAmount = calculateFinalAmount(taxBase, taxAmount);
            
            var invoice = new RenewalInvoice
            {
                InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{customerId}-{normalizedPlanCode}",
                CustomerName = customer.FullName,
                PlanCode = normalizedPlanCode,
                PaymentMethod = normalizedPaymentMethod,
                SeatCount = seatCount,
                BaseAmount = Math.Round(baseAmount, 2, MidpointRounding.AwayFromZero),
                DiscountAmount = Math.Round(discountAmount, 2, MidpointRounding.AwayFromZero),
                SupportFee = Math.Round(supportFee, 2, MidpointRounding.AwayFromZero),
                PaymentFee = Math.Round(paymentFee, 2, MidpointRounding.AwayFromZero),
                TaxAmount = Math.Round(taxAmount, 2, MidpointRounding.AwayFromZero),
                FinalAmount = Math.Round(finalAmount, 2, MidpointRounding.AwayFromZero),
                Notes = _notes.Trim(),
                GeneratedAt = DateTime.UtcNow
            };

            _billingGateway.SaveInvoice(invoice);

            if (!string.IsNullOrWhiteSpace(customer.Email))
            {
                string subject = "Subscription renewal invoice";
                string body =
                    $"Hello {customer.FullName}, your renewal for plan {normalizedPlanCode} " +
                    $"has been prepared. Final amount: {invoice.FinalAmount:F2}.";

                _billingGateway.SendEmail(customer.Email, subject, body);
            }

            return invoice;
        }
        private string normalize(string text)
        {
            return text.Trim().ToUpperInvariant();
        }
        
        private SubscriptionPlan getPlan(string planCode)
        {
            var plan = _planRepository.GetByCode(planCode);

            return plan;
        }
        private Customer getCustomer(int customerId)
        {            
            var customer = _customerRepository.GetById(customerId);
            if (!customer.IsActive)
            {
                throw new InvalidOperationException("Inactive customers cannot renew subscriptions");
            }
            return customer;
        }
        private decimal calculateBaseAmount(SubscriptionPlan plan, int seatCount)
        {
            return (plan.MonthlyPricePerSeat * seatCount * 12m) + plan.SetupFee;
        }

        private decimal calculateDiscount(Customer customer, SubscriptionPlan plan, int seatCount,
            bool useLoyaltyPoints, decimal baseAmount)
        {
            var (discountAmount, notes) = _discountCalculator.calculateDiscount(customer, plan, seatCount, 
                useLoyaltyPoints, baseAmount);
            
            _notes += notes;

            return discountAmount;
        }
        private decimal calculateSubtotalAfterDiscount(decimal baseAmount, decimal discountAmount)
        {
            decimal subtotalAfterDiscount = baseAmount - discountAmount;
            if (subtotalAfterDiscount < 300m)
            {
                subtotalAfterDiscount = 300m;
                _notes += "minimum discounted subtotal applied; ";
            }
            return subtotalAfterDiscount;
        }
        private decimal calculateSupportFee(bool includePremiumSupport, string normalizedPlanCode)
        {
            decimal supportFee = 0m;
            if (includePremiumSupport)
            {
                if (normalizedPlanCode == "START")
                {
                    supportFee = 250m;
                }
                else if (normalizedPlanCode == "PRO")
                {
                    supportFee = 400m;
                }
                else if (normalizedPlanCode == "ENTERPRISE")
                {
                    supportFee = 700m;
                }

                _notes += "premium support included; ";
            }
            return supportFee;
        }
        private decimal calculatePaymentFee(string normalizedPaymentMethod, decimal subtotalAfterDiscount, decimal supportFee)
        {
            decimal paymentFee = 0m;
            if (normalizedPaymentMethod == "CARD")
            {
                paymentFee = (subtotalAfterDiscount + supportFee) * 0.02m;
                _notes += "card payment fee; ";
            }
            else if (normalizedPaymentMethod == "BANK_TRANSFER")
            {
                paymentFee = (subtotalAfterDiscount + supportFee) * 0.01m;
                _notes += "bank transfer fee; ";
            }
            else if (normalizedPaymentMethod == "PAYPAL")
            {
                paymentFee = (subtotalAfterDiscount + supportFee) * 0.035m;
                _notes += "paypal fee; ";
            }
            else if (normalizedPaymentMethod == "INVOICE")
            {
                paymentFee = 0m;
                _notes += "invoice payment; ";
            }
            else
            {
                throw new ArgumentException("Unsupported payment method");
            }
            return paymentFee;
        }
        private decimal calculateTaxRate(Customer customer){
            decimal taxRate = 0.20m;
            if (customer.Country == "Poland")
            {
                taxRate = 0.23m;
            }
            else if (customer.Country == "Germany")
            {
                taxRate = 0.19m;
            }
            else if (customer.Country == "Czech Republic")
            {
                taxRate = 0.21m;
            }
            else if (customer.Country == "Norway")
            {
                taxRate = 0.25m;
            }
            return taxRate;
        }
        private decimal calculateFinalAmount(decimal taxBase, decimal taxAmount)
        {
            decimal finalAmount = taxBase + taxAmount;
            if (finalAmount < 500m)
            {
                finalAmount = 500m;
                _notes += "minimum invoice amount applied; ";
            }
            return finalAmount;
        }
        
    }
}
