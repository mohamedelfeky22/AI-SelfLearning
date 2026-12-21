namespace Lab.Ex05;

public sealed record Sample(int Id, string Lang, bool IsComplaint, string Text);

/// <summary>
/// 40 invented customer messages: 20 complaints, 20 not; 20 English, 20 Arabic.
/// Some are tricky on purpose: polite complaints without angry words, sarcasm,
/// and friendly messages that contain "negative" words such as late, damaged, problem.
/// </summary>
public static class Dataset
{
    public static readonly IReadOnlyList<Sample> All =
    [
        // English - complaints
        new(1, "en", true, "My order arrived two weeks late and nobody answered my emails."),
        new(2, "en", true, "The invoice charges me twice for the same delivery. Please fix this."),
        new(3, "en", true, "This is the third time the driver left the parcel in the rain."),
        new(4, "en", true, "I am very disappointed with the quality of the packaging, half the items were broken."),
        new(5, "en", true, "Your support line kept me on hold for forty minutes and then hung up."),
        new(6, "en", true, "I was promised a refund ten days ago and I still have not received it."),
        new(7, "en", true, "The technician did not show up and I took a day off work for nothing."),
        new(8, "en", true, "I would appreciate it if someone could explain why my shipment has been sitting in your warehouse since Monday."),
        new(9, "en", true, "Thanks a lot for delivering my fridge with a huge dent in the door."),
        new(10, "en", true, "The new portal logs me out every five minutes, it is impossible to finish an order."),

        // English - not complaints
        new(11, "en", false, "Could you tell me your opening hours on Saturday?"),
        new(12, "en", false, "Thank you, the delivery arrived on time and the driver was very helpful."),
        new(13, "en", false, "Please send me a copy of invoice INV-2040 for my records."),
        new(14, "en", false, "I would like to change the delivery address for my next order."),
        new(15, "en", false, "No problem at all with the delay, the new date works fine for us."),
        new(16, "en", false, "Great service as always, I can't complain."),
        new(17, "en", false, "Is it possible to pay the invoice by bank transfer instead of card?"),
        new(18, "en", false, "We confirm the meeting on Tuesday at ten to review the contract."),
        new(19, "en", false, "The damaged box you asked about was replaced last week, everything is fine now, thanks."),
        new(20, "en", false, "How late in the evening can the courier pick up a parcel?"),

        // Arabic - complaints
        new(21, "ar", true, "وصلت الشحنة متأخرة أسبوعين ولم يرد أحد على اتصالاتي."),
        new(22, "ar", true, "الفاتورة فيها مبلغ مكرر، أرجو تصحيح الخطأ فوراً."),
        new(23, "ar", true, "هذه ثالث مرة يترك السائق الطرد أمام الباب تحت المطر."),
        new(24, "ar", true, "أنا مستاء جداً من سوء التغليف، نصف البضاعة وصلت مكسورة."),
        new(25, "ar", true, "انتظرت على خط خدمة العملاء أربعين دقيقة ثم انقطع الاتصال."),
        new(26, "ar", true, "وعدتموني باسترداد المبلغ قبل عشرة أيام ولم يصلني شيء حتى الآن."),
        new(27, "ar", true, "الفني لم يحضر في الموعد وقد أخذت إجازة من عملي بلا فائدة."),
        new(28, "ar", true, "أرجو أن يوضح لي أحدكم لماذا ما زال طلبي في المستودع منذ يوم الاثنين."),
        new(29, "ar", true, "شكراً جزيلاً على توصيل الثلاجة وبابها مخدوش."),
        new(30, "ar", true, "الموقع الجديد يخرجني من الحساب كل خمس دقائق ولا أستطيع إكمال الطلب."),

        // Arabic - not complaints
        new(31, "ar", false, "ما هي ساعات العمل يوم السبت؟"),
        new(32, "ar", false, "شكراً لكم، وصلت الشحنة في موعدها وكان السائق متعاوناً جداً."),
        new(33, "ar", false, "أرجو إرسال نسخة من الفاتورة رقم 3101 للاحتفاظ بها."),
        new(34, "ar", false, "أرغب في تغيير عنوان التسليم للطلب القادم."),
        new(35, "ar", false, "لا توجد أي مشكلة في التأخير، الموعد الجديد مناسب لنا."),
        new(36, "ar", false, "خدمة ممتازة كالعادة، لا شكوى لدينا."),
        new(37, "ar", false, "هل يمكن سداد الفاتورة بالتحويل البنكي بدلاً من البطاقة؟"),
        new(38, "ar", false, "نؤكد موعد الاجتماع يوم الثلاثاء الساعة العاشرة لمراجعة العقد."),
        new(39, "ar", false, "تم استبدال الصندوق التالف الأسبوع الماضي وكل شيء على ما يرام الآن، شكراً."),
        new(40, "ar", false, "حتى أي ساعة في المساء يمكن للمندوب استلام الطرد؟"),
    ];
}
