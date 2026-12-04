# #0001 Responsive Both view can clip stacked bars near 190 × 150 if the ring breakpoint ignores two-line metric headings.

- 2026-12-02T13:35:59Z `issue`: Responsive Both view can clip stacked bars near 190 × 150 if the ring breakpoint ignores two-line metric headings. [src/TokenUsageTracker/MainWindow.xaml.cs]
- 2026-12-02T13:37:11Z `attempt`: Reserve extra height for two-line stacked metric headings before choosing bars and footer. WindowChecks passes at the 190 by 150, 170, and 200 boundaries. (worked)
- 2026-12-02T13:37:18Z `fix`: Choose rings below 170 logical pixels when stacked Both bars use two-line metric headings, and show the footer at 210 or above. Verified by WindowChecks boundary cases.
