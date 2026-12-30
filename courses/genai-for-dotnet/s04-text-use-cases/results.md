# S04 results

Measured on 2026-12-30, local Ollama, temperature 0, seed 42, one run. All data is synthetic.
The planted total mismatch is AR2.

### Extraction: field-level accuracy

| Model | Prompt | Language | vendor | date | total | currency | category | All fields |
|-------|--------|----------|:------:|:----:|:-----:|:--------:|:--------:|:----------:|
| llama3.2 | schema only | English | 5/5 | 1/5 | 5/5 | 5/5 | 0/5 | 16/25 |
| llama3.2 | schema only | Arabic | 5/5 | 1/5 | 5/5 | 0/5 | 0/5 | 11/25 |
| llama3.2 | schema only | Both | 10/10 | 2/10 | 10/10 | 5/10 | 0/10 | 27/50 |
| llama3.2 | schema + rules | English | 5/5 | 5/5 | 5/5 | 5/5 | 5/5 | 25/25 |
| llama3.2 | schema + rules | Arabic | 5/5 | 4/5 | 5/5 | 4/5 | 4/5 | 22/25 |
| llama3.2 | schema + rules | Both | 10/10 | 9/10 | 10/10 | 9/10 | 9/10 | 47/50 |
| qwen2.5:7b-instruct-q4_K_M | schema only | English | 5/5 | 1/5 | 5/5 | 5/5 | 0/5 | 16/25 |
| qwen2.5:7b-instruct-q4_K_M | schema only | Arabic | 5/5 | 1/5 | 5/5 | 0/5 | 0/5 | 11/25 |
| qwen2.5:7b-instruct-q4_K_M | schema only | Both | 10/10 | 2/10 | 10/10 | 5/10 | 0/10 | 27/50 |
| qwen2.5:7b-instruct-q4_K_M | schema + rules | English | 5/5 | 5/5 | 5/5 | 5/5 | 5/5 | 25/25 |
| qwen2.5:7b-instruct-q4_K_M | schema + rules | Arabic | 5/5 | 5/5 | 5/5 | 5/5 | 5/5 | 25/25 |
| qwen2.5:7b-instruct-q4_K_M | schema + rules | Both | 10/10 | 10/10 | 10/10 | 10/10 | 10/10 | 50/50 |

### Extraction checks

| Model | Prompt | No result | Failed validation | Line amounts exact | Flagged as total mismatch | Avg (s) |
|-------|--------|----------:|------------------:|:------------------:|---------------------------|--------:|
| llama3.2 | schema only | 0 | 10 | 7/8 | AR2 | 10.50 |
| llama3.2 | schema + rules | 0 | 0 | 8/8 | AR2 | 10.56 |
| qwen2.5:7b-instruct-q4_K_M | schema only | 0 | 10 | 7/8 | EN1, AR2 | 24.73 |
| qwen2.5:7b-instruct-q4_K_M | schema + rules | 0 | 0 | 8/8 | AR2 | 26.30 |

### Other tasks

| Model | Sentiment | One-line summaries |
|-------|:---------:|:------------------:|
| llama3.2 | 5/6 | 10/10 |
| qwen2.5:7b-instruct-q4_K_M | 6/6 | 10/10 |

## llama3.2

### Extraction, schema only: wrong fields and validation errors

- EN1 date: expected `2026-03-12`, got `12 March 2026`
- EN1 category: expected `Office`, got `Office Supplies`
- EN1 validation: date '12 March 2026' is not a yyyy-MM-dd date
- EN1 validation: category 'Office Supplies' is not allowed
- EN2 category: expected `IT`, got `software licence renewal`
- EN2 validation: category 'software licence renewal' is not allowed
- EN3 date: expected `2026-04-30`, got `April 30, 2026`
- EN3 category: expected `Cleaning`, got `Office cleaning`
- EN3 validation: date 'April 30, 2026' is not a yyyy-MM-dd date
- EN3 validation: category 'Office cleaning' is not allowed
- EN4 date: expected `2026-05-18`, got `18/05/2026`
- EN4 category: expected `Travel`, got `Return flight ticket`
- EN4 validation: date '18/05/2026' is not a yyyy-MM-dd date
- EN4 validation: category 'Return flight ticket' is not allowed
- EN5 date: expected `2026-06-02`, got `2 June 2026`
- EN5 category: expected `Utilities`, got `Electricity bill`
- EN5 validation: date '2 June 2026' is not a yyyy-MM-dd date
- EN5 validation: category 'Electricity bill' is not allowed
- AR1 date: expected `2026-02-07`, got `7 فبراير 2026`
- AR1 currency: expected `SAR`, got `ريال سعودي`
- AR1 category: expected `Office`, got `ملفات وأوراق`
- AR1 validation: date '7 فبراير 2026' is not a yyyy-MM-dd date
- AR1 validation: currency 'ريال سعودي' is not allowed
- AR1 validation: category 'ملفات وأوراق' is not allowed
- AR2 currency: expected `EGP`, got `جنيه مصري`
- AR2 category: expected `IT`, got `صيانة الخادم`
- AR2 validation: currency 'جنيه مصري' is not allowed
- AR2 validation: category 'صيانة الخادم' is not allowed
- AR3 date: expected `2026-05-01`, got `1 مايو 2026`
- AR3 currency: expected `AED`, got `دهرم إماراتي`
- AR3 category: expected `Cleaning`, got `خدمات النظافة`
- AR3 validation: date '1 مايو 2026' is not a yyyy-MM-dd date
- AR3 validation: currency 'دهرم إماراتي' is not allowed
- AR3 validation: category 'خدمات النظافة' is not allowed
- AR4 date: expected `2026-06-15`, got `15 يونيو 2026`
- AR4 currency: expected `SAR`, got `ريال سعودي`
- AR4 category: expected `Travel`, got `تذكرة طيران وإقامة فندقية`
- AR4 validation: date '15 يونيو 2026' is not a yyyy-MM-dd date
- AR4 validation: currency 'ريال سعودي' is not allowed
- AR4 validation: category 'تذكرة طيران وإقامة فندقية' is not allowed
- AR5 date: expected `2026-07-09`, got `09/07/2026`
- AR5 currency: expected `EGP`, got `جنيه مصري`
- AR5 category: expected `Utilities`, got `استهلاك المياه`
- AR5 validation: date '09/07/2026' is not a yyyy-MM-dd date
- AR5 validation: currency 'جنيه مصري' is not allowed
- AR5 validation: category 'استهلاك المياه' is not allowed

### Extraction, schema only: line amounts read

- EN1: [250.00; 40.00; 60.00], total 350.00
- EN2: [1200.0], total 1200.0
- EN3: [400.0; 80.0], total 480.0
- EN4: [3400; 900; 150], total 4450
- EN5: [1830.5; 69.5], total 1900
- AR1: [180; 320], total 500
- AR2: [4000], total 6000
- AR3: [750], total 750
- AR4: [2200; 1100], total 3300
- AR5: [265; 35], total 300

### Extraction, schema + rules: wrong fields and validation errors

- AR2 category: expected `IT`, got `Utilities`
- AR3 currency: expected `AED`, got `SAR`
- AR5 date: expected `2026-07-09`, got `2026-09-07`

### Extraction, schema + rules: line amounts read

- EN1: [250.0; 40.0; 60.0], total 350.0
- EN2: [], total 1200
- EN3: [400.0; 80.0], total 480.0
- EN4: [3400; 900; 150], total 4450
- EN5: [1830.5; 69.5], total 1900.0
- AR1: [180; 320], total 500
- AR2: [4000; 1500], total 6000
- AR3: [], total 750
- AR4: [2200; 1100], total 3300
- AR5: [265; 35], total 300

### Sentiment

- The delivery was quick and everything works perfectly. -> positive (expected positive)
- The printer broke after two days and support never replied. -> negative (expected negative)
- The parcel arrived on Tuesday. It contains one keyboard. -> neutral (expected neutral)
- خدمة ممتازة وموظفون متعاونون، سأتعامل معكم مرة أخرى. -> positive (expected positive)
- تأخر الطلب كثيراً ووصلت العلبة ممزقة. -> negative (expected negative)
- استلمت الطلب اليوم ولم أستخدمه بعد. -> negative (expected neutral)

### Translations (not scored)

- يرجى سداد الفاتورة قبل نهاية الشهر.
  - reference: Please pay the invoice before the end of the month.
  - model: Please pay the bill by the end of the month.
- تم شحن طلبكم وسيصل خلال ثلاثة أيام عمل.
  - reference: Your order has been shipped and will arrive within three working days.
  - model: Your order has been shipped and will arrive within three working days.
- نعتذر عن الخطأ في المبلغ، وسنرسل فاتورة مصححة.
  - reference: We apologise for the error in the amount; we will send a corrected invoice.
  - model: We apologize for the error in the amount, and we will send a corrected invoice.

### Summaries (not scored)

- EN1: Bluewave Office Supplies is due $350.00.
- EN2: Northpeak Software has charged EUR 1,200.00 for the annual software licence renewal.
- EN3: Sparkle Cleaning Services has invoiced $480.00 for office and window cleaning services.
- EN4: Cedar Travel Agency has invoiced a total of 4,450 AED for a trip.
- EN5: The electricity bill is due for payment of 1,900.00 EGP.
- AR1: The invoice from the Office Tree Company totals 500 Saudi Riyals.
- AR2: The company has paid 6000 Egyptian pounds, including maintenance and virus license fees.
- AR3: The company, Al Lamea, is informing customers of a service value of 750 UAE dirhams for April 2026.
- AR4: The total cost of the trip was 3300 Saudi Riyals.
- AR5: The water consumption bill for the city of Medina is 300 Egyptian pounds.

## qwen2.5:7b-instruct-q4_K_M

### Extraction, schema only: wrong fields and validation errors

- EN1 date: expected `2026-03-12`, got `12 March 2026`
- EN1 category: expected `Office`, got `A4 paper, 10 boxes`
- EN1 validation: date '12 March 2026' is not a yyyy-MM-dd date
- EN1 validation: category 'A4 paper, 10 boxes' is not allowed
- EN2 category: expected `IT`, got `Annual software licence renewal`
- EN2 validation: category 'Annual software licence renewal' is not allowed
- EN3 date: expected `2026-04-30`, got `April 30, 2026`
- EN3 category: expected `Cleaning`, got `Invoice`
- EN3 validation: date 'April 30, 2026' is not a yyyy-MM-dd date
- EN3 validation: category 'Invoice' is not allowed
- EN4 date: expected `2026-05-18`, got `18/05/2026`
- EN4 category: expected `Travel`, got `Invoice`
- EN4 validation: date '18/05/2026' is not a yyyy-MM-dd date
- EN4 validation: category 'Invoice' is not allowed
- EN5 date: expected `2026-06-02`, got `2 June 2026`
- EN5 category: expected `Utilities`, got `Electricity bill`
- EN5 validation: date '2 June 2026' is not a yyyy-MM-dd date
- EN5 validation: category 'Electricity bill' is not allowed
- AR1 date: expected `2026-02-07`, got `7 فبراير 2026`
- AR1 currency: expected `SAR`, got `ريال سعودي`
- AR1 category: expected `Office`, got `ملفات وأوراق: 180 ريال سعودي, أحبار طابعة: 320 ريال سعودي`
- AR1 validation: date '7 فبراير 2026' is not a yyyy-MM-dd date
- AR1 validation: currency 'ريال سعودي' is not allowed
- AR1 validation: category 'ملفات وأوراق: 180 ريال سعودي, أحبار طابعة: 320 ريال سعودي' is not allowed
- AR2 currency: expected `EGP`, got `جنيه مصري`
- AR2 category: expected `IT`, got `Services and Licenses`
- AR2 validation: currency 'جنيه مصري' is not allowed
- AR2 validation: category 'Services and Licenses' is not allowed
- AR3 date: expected `2026-05-01`, got `1 مايو 2026`
- AR3 currency: expected `AED`, got `دراهم إماراتي`
- AR3 category: expected `Cleaning`, got `قيمة خدمات النظافة`
- AR3 validation: date '1 مايو 2026' is not a yyyy-MM-dd date
- AR3 validation: currency 'دراهم إماراتي' is not allowed
- AR3 validation: category 'قيمة خدمات النظافة' is not allowed
- AR4 date: expected `2026-06-15`, got `١٥ يونيو ٢٢٢٦`
- AR4 currency: expected `SAR`, got `ريال سعودي`
- AR4 category: expected `Travel`, got `TICKET_FARE`
- AR4 validation: date '١٥ يونيو ٢٢٢٦' is not a yyyy-MM-dd date
- AR4 validation: currency 'ريال سعودي' is not allowed
- AR4 validation: category 'TICKET_FARE' is not allowed
- AR5 date: expected `2026-07-09`, got `09/07/2026`
- AR5 currency: expected `EGP`, got `جنيه مصري`
- AR5 category: expected `Utilities`, got `فاتورة استهلاك المياه`
- AR5 validation: date '09/07/2026' is not a yyyy-MM-dd date
- AR5 validation: currency 'جنيه مصري' is not allowed
- AR5 validation: category 'فاتورة استهلاك المياه' is not allowed

### Extraction, schema only: line amounts read

- EN1: [250.00], total 350.00
- EN2: [1200.00], total 1200.00
- EN3: [400.00; 80.00], total 480.00
- EN4: [3400.00; 900.00; 150.00], total 4450.00
- EN5: [1830.50; 69.50], total 1900.00
- AR1: [180.00; 320.00], total 500.00
- AR2: [4000.00; 1500.00], total 6000.00
- AR3: [750], total 750
- AR4: [2200.00; 1100.00], total 3300.00
- AR5: [265.00; 35.00], total 300.00

### Extraction, schema + rules: wrong fields and validation errors


### Extraction, schema + rules: line amounts read

- EN1: [250.00; 40.00; 60.00], total 350.00
- EN2: [1200.00], total 1200.00
- EN3: [400.00; 80.00], total 480.00
- EN4: [3400; 900; 150], total 4450
- EN5: [1830.50; 69.50], total 1900.00
- AR1: [180; 320], total 500
- AR2: [4000; 1500], total 6000
- AR3: [750], total 750
- AR4: [2200; 1100], total 3300
- AR5: [265; 35], total 300

### Sentiment

- The delivery was quick and everything works perfectly. -> positive (expected positive)
- The printer broke after two days and support never replied. -> negative (expected negative)
- The parcel arrived on Tuesday. It contains one keyboard. -> neutral (expected neutral)
- خدمة ممتازة وموظفون متعاونون، سأتعامل معكم مرة أخرى. -> positive (expected positive)
- تأخر الطلب كثيراً ووصلت العلبة ممزقة. -> negative (expected negative)
- استلمت الطلب اليوم ولم أستخدمه بعد. -> neutral (expected neutral)

### Translations (not scored)

- يرجى سداد الفاتورة قبل نهاية الشهر.
  - reference: Please pay the invoice before the end of the month.
  - model: Please pay the bill before the end of the month.
- تم شحن طلبكم وسيصل خلال ثلاثة أيام عمل.
  - reference: Your order has been shipped and will arrive within three working days.
  - model: Your order has been shipped and will arrive in three working days.
- نعتذر عن الخطأ في المبلغ، وسنرسل فاتورة مصححة.
  - reference: We apologise for the error in the amount; we will send a corrected invoice.
  - model: We apologize for the amount error, and we will send a corrected invoice.

### Summaries (not scored)

- EN1: The invoice from Bluewave Office Supplies on 12 March 2026 lists the purchase of A4 paper, ballpoint pens, and staplers for a total due of USD 350.00.
- EN2: This email confirms a charge of EUR 1,200.00 for the annual software licence renewal, with the date of renewal set for 2026-01-05.
- EN3: Sparkle Cleaning Services issued an invoice for $480.00 for office cleaning and window cleaning services rendered in April 2026.
- EN4: The invoice from Cedar Travel Agency totals 4,450 AED for a return flight ticket, hotel stay, and airport transfer.
- EN5: Metro Power Company's electricity bill for 2 June 2026 totals 1,900.00 EGP including consumption and service fees.
- AR1: The invoice from النخيل للأدوات المكتبية for 180 Saudi Riyal for files and papers and 320 Saudi Riyal for printer ink totals 500 Saudi Riyal, dated February 7, 2026.
- AR2: The invoice for server maintenance and antivirus license totals 6000 Egyptian pounds.
- AR3: The document informs valued customers that the cleaning services fee for April is 750 UAE dirhams, effective May 1, 2026, from Lumosa Cleaning Services.
- AR4: The travel agency receipt for a flight and hotel stay totals 3300 Saudi Riyals.
- AR5: The document is a water bill for 265 Egyptian pounds with a service fee of 35 Egyptian pounds, totaling 300 Egyptian pounds, dated July 9, 2026.

