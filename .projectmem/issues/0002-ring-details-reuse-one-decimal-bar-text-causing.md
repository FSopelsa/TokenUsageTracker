# #0002 Ring details reuse one-decimal bar text, causing a 99.96 percent remaining reading to appear as 100 percent in the tooltip and accessibility description.

- 2026-12-02T13:45:05Z `issue`: Ring details reuse one-decimal bar text, causing a 99.96 percent remaining reading to appear as 100 percent in the tooltip and accessibility description. [src/TokenUsageTracker/MainWindow.xaml.cs]
- 2026-12-02T13:46:50Z `attempt`: Use the underlying remaining percentage in ring details while retaining the whole percent in the ring. Regression for 99.96 percent failed before the change and passed after. (worked)
- 2026-12-02T13:47:04Z `fix`: Ring details and UI Automation now format the underlying remaining percentage independently. WindowChecks verifies that 99.96 percent never appears as 100 percent in details.
