namespace HomeBudget.Services
{
    /// <summary>
    /// Centralny punkt dostępu do aktywnej instancji wewnętrznego API (łatwo wymienialny np. w testach jednostkowych).
    /// </summary>
    public static class BudgetApiProvider
    {
        public static IBudgetApi Current { get; set; } = new BudgetApiService();
    }
}
