namespace Lab.Ex04;

public sealed record Doc(string Id, string Type, string Lang, string Text);

public sealed record GoldenQuestion(string Question, string DocId, string Note);

/// <summary>
/// 15 invented documents (5 contracts, 5 invoices, 5 letters; 6 of them in Arabic) and 12 questions
/// with the id of the document that contains the answer. No real company, person or amount.
/// Each document = its own text + the standard closing text of its type. The shared closing text is
/// deliberate: real contracts and invoices repeat the same clauses, and that noise makes retrieval harder.
/// </summary>
public static class Corpus
{
    private const string ContractTermsEn =
        "General terms. Confidentiality: each party shall keep confidential all commercial and technical information received from the other party and shall not disclose it to any third party without prior written consent, except where disclosure is required by law. Force majeure: neither party is liable for a delay or failure to perform caused by events beyond its reasonable control, including natural disasters, strikes or government action, provided that it informs the other party without delay. Amendments: any change to this agreement is valid only if made in writing and signed by both parties. Governing law and disputes: this agreement is governed by the laws of the fictional State of Avalon. The parties shall first try to settle any dispute amicably within thirty days; after that the dispute is referred to the commercial court of Port Avalon. Notices: all notices must be sent in writing to the addresses stated at the top of this agreement.";

    private const string InvoiceTermsEn =
        "Payment instructions. Please pay by bank transfer to the account shown below and quote the invoice number as the payment reference. Bank: First Avalon Bank (fictional), account number 000-000-0000. Late payments are subject to interest of 1.5 percent per month on the outstanding balance. Please check the invoice within seven days of receipt; after that it is considered accepted. This invoice was generated electronically and is valid without a signature. Thank you for your business.";

    private const string LetterClosingEn =
        "We remain available for any question regarding this letter. Please quote the reference number above in all further correspondence so that we can find your file quickly. You can reach our office on working days between nine and five, by post at the address in the letterhead or by email. This letter is sent without prejudice to any rights of either party. Yours faithfully.";

    private const string ContractTermsAr =
        "أحكام عامة. السرية: يلتزم كل طرف بالمحافظة على سرية جميع المعلومات التجارية والفنية التي يحصل عليها من الطرف الآخر، ولا يجوز له إفشاؤها لأي طرف ثالث دون موافقة خطية مسبقة، إلا إذا كان الإفشاء مطلوباً بموجب القانون. القوة القاهرة: لا يعد أي من الطرفين مسؤولاً عن التأخير أو عدم التنفيذ الناتج عن ظروف خارجة عن إرادته مثل الكوارث الطبيعية أو الإضرابات أو القرارات الحكومية، بشرط إخطار الطرف الآخر فوراً. التعديلات: لا يعتد بأي تعديل على هذا العقد إلا إذا كان مكتوباً وموقعاً من الطرفين. القانون الواجب التطبيق وتسوية المنازعات: يخضع هذا العقد لقوانين دولة الواحة الافتراضية، ويسعى الطرفان إلى حل أي نزاع ودياً خلال ثلاثين يوماً، وبعدها يحال النزاع إلى المحكمة التجارية في مدينة الواحة. الإخطارات: ترسل جميع الإخطارات كتابةً إلى العناوين المذكورة في صدر هذا العقد.";

    private const string InvoiceTermsAr =
        "تعليمات السداد. يرجى السداد بالتحويل البنكي إلى الحساب المبين أدناه مع ذكر رقم الفاتورة كمرجع للدفع. البنك: بنك الواحة الأول (افتراضي)، رقم الحساب 0000-000-000. تخضع المبالغ المتأخرة لغرامة تأخير بنسبة 1.5 بالمئة شهرياً على الرصيد المستحق. يرجى مراجعة الفاتورة خلال سبعة أيام من استلامها، وبعد ذلك تعتبر مقبولة. صدرت هذه الفاتورة إلكترونياً وهي صالحة بدون توقيع. شكراً لتعاملكم معنا.";

    private const string LetterClosingAr =
        "نبقى على استعداد للرد على أي استفسار بخصوص هذا الخطاب. يرجى ذكر الرقم المرجعي أعلاه في جميع المراسلات القادمة حتى نتمكن من الوصول إلى ملفكم بسرعة. يمكنكم التواصل مع مكتبنا في أيام العمل من الساعة التاسعة صباحاً حتى الخامسة مساءً. وتفضلوا بقبول فائق الاحترام والتقدير.";

    public static readonly IReadOnlyList<Doc> Documents =
    [
        // ---------------------------------------------------------------- contracts
        new("C01", "contract", "en",
            "OFFICE LEASE AGREEMENT. Reference C01. Parties: Juniper Properties (the landlord) and Blue Heron Logistics (the tenant). Premises: the landlord lets to the tenant 240 square metres of office space on the second floor of 18 Cedar Street, together with six parking spaces in the basement. Term: the lease runs for 36 months starting on 1 February 2025. Rent: the monthly rent is 4,200 USD, payable in advance on the first day of each month. A security deposit equal to two months of rent is paid on signature and is returned within 30 days after the end of the lease, less the cost of any damage. Use: the premises may be used only as offices; storage of goods for sale is not allowed. Maintenance: the landlord is responsible for the roof, the lifts and the central air conditioning; the tenant is responsible for interior repairs and for cleaning. Subletting requires the written consent of the landlord. Termination: either party may terminate the lease early with 90 days written notice; if the tenant leaves earlier without notice, the security deposit is forfeited. "
            + ContractTermsEn),

        new("C02", "contract", "en",
            "CLEANING SERVICES CONTRACT. Reference C02. Parties: Maple Facility Care (the contractor) and Blue Heron Logistics (the client). Scope: the contractor cleans the client's offices at 18 Cedar Street five days per week, Monday to Friday, after 18:00. The service covers floors, desks, kitchens and washrooms; windows are cleaned once per month. Materials: the contractor supplies all cleaning products and equipment, and uses only products approved for office use. Staff: the contractor's employees wear identification badges and are covered by the contractor's own insurance. Fee: the client pays a fixed fee of 950 USD per month; extra visits requested by the client, such as deep cleaning after an event, are charged at 120 USD per visit. Duration and renewal: the contract starts on 1 March 2025 for 12 months and renews automatically for further periods of 12 months unless one party cancels in writing at least 30 days before the renewal date. Quality: the client may report a missed or poor service within two working days, and the contractor repeats the service free of charge. "
            + ContractTermsEn),

        new("C03", "contract", "en",
            "SOFTWARE MAINTENANCE AGREEMENT. Reference C03. Parties: Lantern Systems (the vendor) and Blue Heron Logistics (the customer). Subject: the vendor maintains and supports the warehouse tracking software installed at the customer's sites, including the mobile scanner application. Service levels: the help desk is open on working days from 08:00 to 18:00. For a critical incident, meaning that shipments cannot be scanned or tracked at all, the vendor responds within 4 hours and works without interruption until a workaround exists. For a normal incident the vendor responds within two working days. Updates: the vendor delivers two planned releases per year and security fixes when needed; installation is done outside working hours. Fees: the annual fee is 18,000 USD, invoiced in four equal quarterly instalments of 4,500 USD. Work outside the scope, such as new reports, is quoted separately at a daily rate of 700 USD. Data: the vendor may access customer data only to solve an incident and must delete any copy afterwards. Term: three years from 1 January 2025; the customer may end the agreement at the end of any year with 60 days notice. "
            + ContractTermsEn),

        new("C04", "contract", "ar",
            "عقد توريد مواد تعبئة وتغليف. المرجع C04. الطرفان: شركة النخيل للتغليف (المورد) وشركة البلشون الأزرق للخدمات اللوجستية (المشتري). موضوع العقد: يلتزم المورد بتوريد صناديق كرتون مقوى وأشرطة لاصقة وأغطية بلاستيكية إلى مستودع المشتري وفق الكميات المحددة في أوامر الشراء الشهرية. الأسعار: سعر الصندوق الكرتوني الكبير 2.40 دولار وسعر الصندوق الصغير 1.10 دولار، وتبقى الأسعار ثابتة طوال السنة الأولى من العقد. التسليم: يتم التسليم خلال خمسة أيام عمل من تاريخ استلام أمر الشراء. غرامة التأخير: إذا تأخر المورد عن موعد التسليم يدفع غرامة قدرها 2 بالمئة من قيمة الطلبية عن كل أسبوع تأخير، بحد أقصى 10 بالمئة من قيمة الطلبية. الجودة: يحق للمشتري رفض أي شحنة تحتوي على أكثر من 3 بالمئة من الصناديق التالفة، ويستبدلها المورد على نفقته خلال أسبوع. الدفع: يسدد المشتري قيمة كل فاتورة خلال 45 يوماً من تاريخها. المدة: سنتان تبدأ من 1 أبريل 2025، ويجوز لأي طرف إنهاء العقد بإخطار خطي مدته 60 يوماً. "
            + ContractTermsAr),

        new("C05", "contract", "ar",
            "عقد عمل. المرجع C05. الطرفان: شركة البلشون الأزرق للخدمات اللوجستية (صاحب العمل) والسيد سامي الراشد (الموظف). الوظيفة: يعمل الموظف بوظيفة محاسب أول في الإدارة المالية ويتبع مباشرة للمدير المالي. تاريخ المباشرة: 1 مايو 2025. فترة التجربة: يخضع الموظف لفترة تجربة مدتها ثلاثة أشهر، ويجوز لأي من الطرفين إنهاء العقد خلالها بإخطار مدته أسبوع واحد. الراتب: يتقاضى الموظف راتباً شهرياً إجمالياً قدره 3,200 دولار يدفع في آخر يوم عمل من كل شهر، إضافة إلى بدل مواصلات شهري قدره 150 دولاراً. ساعات العمل: أربعون ساعة أسبوعياً من الأحد إلى الخميس. الإجازات: يستحق الموظف إجازة سنوية مدفوعة مدتها 21 يوم عمل، ويجوز ترحيل خمسة أيام كحد أقصى إلى السنة التالية. التأمين: يوفر صاحب العمل تأميناً صحياً للموظف وأفراد أسرته. إنهاء العقد: بعد فترة التجربة يلتزم الطرف الراغب في إنهاء العقد بإخطار خطي مدته شهران. "
            + ContractTermsAr),

        // ---------------------------------------------------------------- invoices
        new("I01", "invoice", "en",
            "INVOICE INV-2031. Reference I01. Supplier: Lantern Systems. Customer: Blue Heron Logistics, 18 Cedar Street. Invoice date: 2 January 2025. Due date: 1 February 2025. Description: maintenance and support of the warehouse tracking software for the first quarter, January to March 2025, as agreed in the software maintenance agreement. Quarterly instalment: 4,500.00 USD. Additional work: one day of on-site training for new warehouse staff on the mobile scanner application, 700.00 USD. Subtotal: 5,200.00 USD. Sales tax at 5 percent: 260.00 USD. Total due: 5,460.00 USD. Purchase order: PO-7781. Contact for questions about this invoice: accounts department of Lantern Systems. "
            + InvoiceTermsEn),

        new("I02", "invoice", "en",
            "INVOICE INV-2040. Reference I02. Supplier: Quill Stationery. Customer: Blue Heron Logistics, 18 Cedar Street. Invoice date: 14 March 2025. Due date: 13 April 2025. Items delivered: 40 boxes of A4 printer paper at 9.50 USD per box, 380.00 USD; 6 black toner cartridges at 62.00 USD each, 372.00 USD; 25 packs of shipping labels at 4.00 USD per pack, 100.00 USD; 12 whiteboard markers, 18.00 USD. Subtotal: 870.00 USD. Delivery charge: 25.00 USD. Sales tax at 5 percent: 44.75 USD. Total due: 939.75 USD. Delivery note DN-5520 was signed by the reception desk on 12 March 2025. Purchase order: PO-7802. "
            + InvoiceTermsEn),

        new("I03", "invoice", "en",
            "INVOICE INV-2055. Reference I03. Supplier: Redwood Freight. Customer: Blue Heron Logistics. Invoice date: 28 March 2025. Due date: 27 April 2025. Services: road transport of 14 pallets of garden furniture from the Port Avalon terminal to the customer's northern warehouse, distance 310 kilometres, 1,240.00 USD. Fuel surcharge because of the detour around the closed mountain road: 86.00 USD. Waiting time at the terminal, two hours at 45.00 USD per hour: 90.00 USD. Tail-lift unloading: 60.00 USD. Subtotal: 1,476.00 USD. Sales tax at 5 percent: 73.80 USD. Total due: 1,549.80 USD. Consignment note CN-90417. The goods were delivered on 26 March 2025 and received without remarks. "
            + InvoiceTermsEn),

        new("I04", "invoice", "ar",
            "فاتورة رقم ف-3101. المرجع I04. المورد: شركة النخيل للتغليف. العميل: شركة البلشون الأزرق للخدمات اللوجستية. تاريخ الفاتورة: 10 مايو 2025. تاريخ الاستحقاق: 24 يونيو 2025. البيان: توريد مواد تعبئة حسب أمر الشراء رقم 7840. صناديق كرتون كبيرة عدد 2000 بسعر 2.40 دولار للصندوق: 4,800.00 دولار. صناديق كرتون صغيرة عدد 1500 بسعر 1.10 دولار للصندوق: 1,650.00 دولار. أشرطة لاصقة عدد 300 لفة بسعر 1.50 دولار: 450.00 دولار. المجموع قبل الضريبة: 6,900.00 دولار. ضريبة المبيعات بنسبة 5 بالمئة: 345.00 دولار. الإجمالي المستحق: 7,245.00 دولار. تم تسليم البضاعة إلى مستودع المشتري بتاريخ 8 مايو 2025 بموجب إذن التسليم رقم 6612. "
            + InvoiceTermsAr),

        new("I05", "invoice", "ar",
            "فاتورة رقم ف-3120. المرجع I05. المورد: مؤسسة النسيم للتكييف والتبريد. العميل: شركة البلشون الأزرق للخدمات اللوجستية. تاريخ الفاتورة: 3 يونيو 2025. تاريخ الاستحقاق: 3 يوليو 2025. البيان: صيانة دورية لأجهزة التكييف في المكاتب والمستودع الشمالي. تنظيف وفحص 12 مكيفاً بسعر 35.00 دولاراً للمكيف: 420.00 دولاراً. تعبئة غاز التبريد لثلاثة مكيفات: 180.00 دولاراً. استبدال ضاغط تالف في مكيف غرفة الخوادم: 400.00 دولار. المجموع قبل الضريبة: 1,000.00 دولار. ضريبة المبيعات بنسبة 5 بالمئة: 50.00 دولاراً. الإجمالي المستحق: 1,050.00 دولاراً. نفذ الفني الأعمال يومي 1 و2 يونيو 2025، ويشمل استبدال الضاغط ضماناً لمدة ستة أشهر. "
            + InvoiceTermsAr),

        // ---------------------------------------------------------------- letters
        new("L01", "letter", "en",
            "LETTER OF COMPLAINT. Reference L01. From: Hollis Garden Centre. To: Blue Heron Logistics, customer service. Date: 4 April 2025. Dear Sir or Madam, I am writing about order 55-2190, a pallet of garden tools that you promised to deliver on 20 March. The pallet arrived only on 29 March, nine days late, and nobody called us to explain the delay. When we opened it we found that two boxes of pruning shears were crushed and cannot be sold. Because of the delay we missed the first weekend of the spring season and had to send customers away. I ask you to refund the delivery fee, to replace the two damaged boxes and to tell me how you will prevent this from happening again. I have been your customer for six years and I expect a clear answer within ten days. "
            + LetterClosingEn),

        new("L02", "letter", "en",
            "REPLY TO YOUR COMPLAINT. Reference L02. From: Blue Heron Logistics, customer service. To: Hollis Garden Centre. Date: 9 April 2025. Dear Ms Hollis, thank you for your letter about order 55-2190. You are right, and we apologise. The shipment was held back because a mountain road was closed and our team failed to inform you. We will refund the delivery fee of 85 USD to your account this week. Two new boxes of pruning shears leave our warehouse tomorrow at no cost to you. In addition, we offer you a discount of 10 percent on your next order as a sign of goodwill. To avoid the same problem, customers now receive an automatic message when a shipment is more than one day late. Please contact me directly if anything is still missing. "
            + LetterClosingEn),

        new("L03", "letter", "en",
            "NOTICE OF RENT INCREASE. Reference L03. From: Juniper Properties. To: Blue Heron Logistics. Date: 15 October 2025. Dear tenant, in line with the lease for the offices at 18 Cedar Street we inform you that the monthly rent will increase by 3 percent from 1 February 2026. The new monthly rent will therefore be 4,326 USD. The increase reflects higher costs for building insurance and for the maintenance of the lifts. The number of parking spaces and all other conditions of the lease stay the same. The security deposit does not need to be adjusted. If you would like to discuss the increase, please contact our office before 30 November 2025. "
            + LetterClosingEn),

        new("L04", "letter", "ar",
            "خطاب تذكير بالسداد. المرجع L04. من: شركة النخيل للتغليف، إدارة الحسابات. إلى: شركة البلشون الأزرق للخدمات اللوجستية. التاريخ: 5 يوليو 2025. السادة الكرام، نود تذكيركم بأن الفاتورة رقم ف-3101 بمبلغ 7,245.00 دولار قد استحقت بتاريخ 24 يونيو 2025 ولم يصلنا المبلغ حتى اليوم. نرجو منكم تسوية المبلغ المتأخر في موعد أقصاه 20 يوليو 2025. في حال عدم السداد قبل هذا الموعد سنضطر إلى إيقاف توريد الطلبيات الجديدة وتطبيق غرامة التأخير المنصوص عليها في الفاتورة. إذا كنتم قد سددتم المبلغ خلال الأيام الماضية فنرجو اعتبار هذا الخطاب لاغياً وإرسال صورة من إشعار التحويل. "
            + LetterClosingAr),

        new("L05", "letter", "ar",
            "طلب تمديد مهلة التسليم. المرجع L05. من: شركة النخيل للتغليف. إلى: شركة البلشون الأزرق للخدمات اللوجستية، إدارة المشتريات. التاريخ: 18 أغسطس 2025. السادة الكرام، بالإشارة إلى أمر الشراء رقم 7905 الخاص بتوريد 3000 صندوق كرتون، نحيطكم علماً بأن عطلاً مفاجئاً أصاب خط الإنتاج الرئيسي في مصنعنا وتوقف العمل عليه أربعة أيام. لذلك نطلب تمديد مهلة التسليم عشرة أيام إضافية ليصبح الموعد الجديد 5 سبتمبر 2025 بدلاً من 26 أغسطس 2025. ونظراً لأن التأخير خارج عن إرادتنا نرجو إعفاءنا من غرامة التأخير عن هذه الطلبية، ونعرض في المقابل خصماً قدره 3 بالمئة على قيمتها. نأمل موافقتكم الخطية على هذا الطلب. "
            + LetterClosingAr),
    ];

    public static readonly IReadOnlyList<GoldenQuestion> Golden =
    [
        new("What is the monthly rent for the Cedar Street office in the lease?", "C01", "en, keyword overlap; L03 is a distractor"),
        new("How quickly must the software vendor respond to a critical incident?", "C03", "en, keyword overlap"),
        new("How many days before the renewal date must the cleaning contract be cancelled?", "C02", "en, keyword overlap"),
        new("Which invoice charges for toner cartridges?", "I02", "en, one rare keyword"),
        new("How much extra was billed for fuel on the trucking job?", "I03", "en, paraphrase (text says 'fuel surcharge', 'road transport')"),
        new("What did the company give the garden centre to make up for the late shipment?", "L02", "en, paraphrase; L01 is a distractor"),
        new("By what percentage will the landlord raise the rent?", "L03", "en, paraphrase; C01 is a distractor"),
        new("ما هي مدة فترة التجربة في عقد العمل؟", "C05", "ar, keyword overlap"),
        new("كم يبلغ إجمالي فاتورة صيانة المكيفات؟", "I05", "ar, keyword overlap"),
        new("ما الغرامة التي يدفعها المورد إذا تأخر في تسليم مواد التعبئة؟", "C04", "ar; I04, L04 and L05 mention late fees too"),
        new("What is the deadline in the payment reminder letter for settling the overdue amount?", "L04", "cross-lingual: English question, Arabic document"),
        new("ما هو زمن الاستجابة للأعطال الحرجة في اتفاقية صيانة البرمجيات؟", "C03", "cross-lingual: Arabic question, English document"),
    ];
}
