using System.Net;
using Ecommerce.Models;

namespace Ecommerce.Helpers
{
    // All transactional emails the app sends (order lifecycle + auth).
    // Built as inline-styled, table-based layouts (not <style> blocks /
    // flexbox) because that's what actually renders consistently across
    // Gmail, Outlook, and mobile mail clients - the standard approach for
    // professional transactional email, as opposed to just reusing
    // app-page CSS.
    public static class EmailTemplates
    {
        private const string BrandColor = "#0d6efd";
        private const string TextColor = "#212529";
        private const string MutedColor = "#6c757d";
        private const string BorderColor = "#e9ecef";
        private const string StoreName = "Ma Mamata Store";
        private const string SupportEmail = "saifulislam01686935887@gmail.com";
        private const string SupportWhatsApp = "01686935887";

        private static string Wrap(string bannerColor, string bannerLabel, string headline, string bodyHtml, string? ctaText = null, string? ctaUrl = null)
        {
            var cta = ctaText != null && ctaUrl != null ? $@"
              <tr>
                <td align='center' style='padding: 8px 40px 32px 40px;'>
                  <a href='{ctaUrl}' target='_blank'
                     style='display:inline-block; background-color:{BrandColor}; color:#ffffff; text-decoration:none;
                            font-family:Arial,Helvetica,sans-serif; font-size:15px; font-weight:bold;
                            padding:13px 32px; border-radius:6px;'>
                    {ctaText}
                  </a>
                </td>
              </tr>" : "";

            return $@"
<!DOCTYPE html>
<html>
<head>
  <meta charset='UTF-8'>
  <meta name='viewport' content='width=device-width, initial-scale=1.0'>
  <title>{StoreName}</title>
</head>
<body style='margin:0; padding:0; background-color:#f2f3f5; font-family:Arial,Helvetica,sans-serif;'>
  <table role='presentation' width='100%' cellpadding='0' cellspacing='0' style='background-color:#f2f3f5; padding: 32px 16px;'>
    <tr>
      <td align='center'>
        <table role='presentation' width='600' cellpadding='0' cellspacing='0'
               style='background-color:#ffffff; border-radius:10px; overflow:hidden; max-width:600px; width:100%; box-shadow:0 1px 4px rgba(0,0,0,0.08);'>

          <!-- Header -->
          <tr>
            <td style='background-color:{TextColor}; padding:22px 40px;'>
              <span style='color:#ffffff; font-size:20px; font-weight:bold; letter-spacing:0.3px;'>
                🛍️ {StoreName}
              </span>
            </td>
          </tr>

          <!-- Status banner -->
          <tr>
            <td style='background-color:{bannerColor}; padding:12px 40px;'>
              <span style='color:#ffffff; font-size:13px; font-weight:bold; text-transform:uppercase; letter-spacing:0.5px;'>
                {bannerLabel}
              </span>
            </td>
          </tr>

          <!-- Headline -->
          <tr>
            <td style='padding:32px 40px 8px 40px;'>
              <h1 style='margin:0; font-size:22px; color:{TextColor}; font-family:Arial,Helvetica,sans-serif;'>{headline}</h1>
            </td>
          </tr>

          <!-- Body -->
          <tr>
            <td style='padding:8px 40px 24px 40px; font-size:14px; line-height:1.6; color:{TextColor};'>
              {bodyHtml}
            </td>
          </tr>
{cta}
          <!-- Footer -->
          <tr>
            <td style='background-color:#f8f9fa; padding:24px 40px; border-top:1px solid {BorderColor};'>
              <p style='margin:0 0 8px 0; font-size:12px; color:{MutedColor}; font-family:Arial,Helvetica,sans-serif;'>
                Need help with this order? Contact us at
                <a href='mailto:{SupportEmail}' style='color:{BrandColor}; text-decoration:none;'>{SupportEmail}</a>
                or WhatsApp <a href='https://wa.me/{SupportWhatsApp}' style='color:{BrandColor}; text-decoration:none;'>{SupportWhatsApp}</a>.
              </p>
              <p style='margin:0; font-size:12px; color:{MutedColor}; font-family:Arial,Helvetica,sans-serif;'>
                &copy; {DateTime.Now.Year} {StoreName}. All rights reserved.
              </p>
            </td>
          </tr>

        </table>
      </td>
    </tr>
  </table>
</body>
</html>";
        }

        private static string ItemsTable(IEnumerable<CartItem> items, decimal deliveryCharge, decimal total)
        {
            var rows = string.Concat(items.Select((i, idx) => $@"
                <tr style='background-color:{(idx % 2 == 0 ? "#ffffff" : "#f8f9fa")};'>
                  <td style='padding:10px 12px; font-size:13px; color:{TextColor}; border-bottom:1px solid {BorderColor};'>{WebUtility.HtmlEncode(i.ProductName)}</td>
                  <td align='center' style='padding:10px 12px; font-size:13px; color:{MutedColor}; border-bottom:1px solid {BorderColor};'>{i.Quantity}</td>
                  <td align='right' style='padding:10px 12px; font-size:13px; color:{TextColor}; border-bottom:1px solid {BorderColor};'>৳{(i.Price * i.Quantity):N0}</td>
                </tr>"));

            return $@"
                <table role='presentation' width='100%' cellpadding='0' cellspacing='0' style='margin:16px 0; border:1px solid {BorderColor}; border-radius:6px; overflow:hidden;'>
                  <tr style='background-color:{TextColor};'>
                    <th align='left' style='padding:10px 12px; font-size:12px; color:#ffffff; text-transform:uppercase; letter-spacing:0.3px;'>Item</th>
                    <th align='center' style='padding:10px 12px; font-size:12px; color:#ffffff; text-transform:uppercase; letter-spacing:0.3px;'>Qty</th>
                    <th align='right' style='padding:10px 12px; font-size:12px; color:#ffffff; text-transform:uppercase; letter-spacing:0.3px;'>Price</th>
                  </tr>
                  {rows}
                  <tr>
                    <td colspan='2' style='padding:10px 12px; font-size:13px; color:{MutedColor};'>Delivery Charge</td>
                    <td align='right' style='padding:10px 12px; font-size:13px; color:{TextColor};'>৳{deliveryCharge:N0}</td>
                  </tr>
                  <tr style='background-color:#f8f9fa;'>
                    <td colspan='2' style='padding:12px; font-size:14px; font-weight:bold; color:{TextColor}; border-top:2px solid {TextColor};'>Total</td>
                    <td align='right' style='padding:12px; font-size:15px; font-weight:bold; color:{BrandColor}; border-top:2px solid {TextColor};'>৳{total:N0}</td>
                  </tr>
                </table>";
        }

        public static (string Subject, string Body) OrderPlaced(Order order, IEnumerable<CartItem> items, string? trackingUrl = null)
        {
            var body = $@"
                <p style='margin:0 0 4px 0;'>Hi {WebUtility.HtmlEncode(order.CustomerName)},</p>
                <p style='margin:0 0 4px 0;'>Thanks for shopping with us! Here's a summary of your order:</p>
                {ItemsTable(items, order.DeliveryCharge, order.TotalAmount)}
                <table role='presentation' width='100%' cellpadding='0' cellspacing='0' style='margin-top:8px; font-size:13px; color:{MutedColor};'>
                  <tr><td style='padding:3px 0;'><strong style='color:{TextColor};'>Order ID:</strong> #{order.OrderId}</td></tr>
                  <tr><td style='padding:3px 0;'><strong style='color:{TextColor};'>Tracking Number:</strong> {WebUtility.HtmlEncode(order.TrackingNumber)}</td></tr>
                  <tr><td style='padding:3px 0;'><strong style='color:{TextColor};'>Delivery Address:</strong> {WebUtility.HtmlEncode(order.CustomerAddress)}</td></tr>
                  <tr><td style='padding:3px 0;'><strong style='color:{TextColor};'>Payment Method:</strong> Cash on Delivery</td></tr>
                </table>
                <p style='margin:16px 0 0 0;'>We'll send you another email as soon as your order is out for delivery.</p>";

            return ($"Order Confirmed - #{order.OrderId} | {StoreName}",
                Wrap(BrandColor, "Order Confirmed", "Your order is on its way to being packed! 🎉", body, "Track Your Order", trackingUrl));
        }

        public static (string Subject, string Body) OrderDelivered(Order order, string? feedbackUrl = null)
        {
            const string SuccessColor = "#198754";
            var body = $@"
                <p style='margin:0 0 4px 0;'>Hi {WebUtility.HtmlEncode(order.CustomerName)},</p>
                <p style='margin:0 0 12px 0;'>
                  Your order <strong>#{order.OrderId}</strong> has been delivered. We hope you love it!
                </p>
                <table role='presentation' width='100%' cellpadding='0' cellspacing='0'
                       style='background-color:#f8f9fa; border-radius:6px; margin:12px 0;'>
                  <tr><td style='padding:14px 16px; font-size:14px; color:{TextColor};'>
                    <strong>Total paid:</strong> ৳{order.TotalAmount:N0} &nbsp;•&nbsp; <strong>Delivered:</strong> {DateTime.Now:dd MMM yyyy}
                  </td></tr>
                </table>
                <p style='margin:16px 0 0 0;'>We'd love to hear what you think - your feedback helps other customers too.</p>";

            return ($"Delivered! Order #{order.OrderId} | {StoreName}",
                Wrap(SuccessColor, "Delivered", "Your package has arrived! 📦", body, "Leave Feedback", feedbackUrl));
        }

        public static (string Subject, string Body) PaymentConfirmed(Order order)
        {
            const string TealColor = "#0aa2a2";
            var body = $@"
                <p style='margin:0 0 4px 0;'>Hi {WebUtility.HtmlEncode(order.CustomerName)},</p>
                <p style='margin:0 0 12px 0;'>
                  We've received your cash payment for order <strong>#{order.OrderId}</strong>. Here's your receipt:
                </p>
                <table role='presentation' width='100%' cellpadding='0' cellspacing='0'
                       style='border:1px solid {BorderColor}; border-radius:6px; margin:12px 0;'>
                  <tr>
                    <td style='padding:14px 16px; font-size:14px; color:{MutedColor};'>Order</td>
                    <td align='right' style='padding:14px 16px; font-size:14px; color:{TextColor};'>#{order.OrderId}</td>
                  </tr>
                  <tr style='background-color:#f8f9fa;'>
                    <td style='padding:14px 16px; font-size:14px; color:{MutedColor};'>Payment Method</td>
                    <td align='right' style='padding:14px 16px; font-size:14px; color:{TextColor};'>Cash on Delivery</td>
                  </tr>
                  <tr>
                    <td style='padding:14px 16px; font-size:15px; font-weight:bold; color:{TextColor}; border-top:2px solid {TextColor};'>Amount Received</td>
                    <td align='right' style='padding:14px 16px; font-size:15px; font-weight:bold; color:{TealColor}; border-top:2px solid {TextColor};'>৳{order.TotalAmount:N0}</td>
                  </tr>
                </table>
                <p style='margin:16px 0 0 0;'>Thank you for shopping with {StoreName}!</p>";

            return ($"Payment Received - Order #{order.OrderId} | {StoreName}",
                Wrap(TealColor, "Payment Confirmed", "Thanks for your payment! ✅", body));
        }

        public static (string Subject, string Body) PasswordReset(string userName, string resetUrl)
        {
            var body = $@"
                <p style='margin:0 0 4px 0;'>Hi {WebUtility.HtmlEncode(userName)},</p>
                <p style='margin:0 0 12px 0;'>
                  We received a request to reset the password for your {StoreName} account. Click the button below to choose a new one.
                </p>
                <p style='margin:0; font-size:12px; color:{MutedColor};'>
                  If you didn't request this, you can safely ignore this email - your password won't change.
                </p>";

            return ("Reset Your Password | " + StoreName,
                Wrap(BrandColor, "Password Reset", "Reset your password", body, "Reset Password", resetUrl));
        }
    }
}
