document.addEventListener("DOMContentLoaded", function () {
    unsubscribedNumbersManager.init();
});

const unsubscribedNumbersManager = {
    cache: {},

    init: function () {
        this.cacheDOM();
        this.bindEvents();
    },

    cacheDOM: function () {
        this.cache.filterButton = document.getElementById('btnFilter');
        this.cache.clearButton = document.getElementById('btnClear');
        this.cache.numberInput = document.getElementById("FilterNumber");
        this.cache.channelInput = document.getElementById("FilterWABANumber");
        this.cache.gridElement = document.querySelector(".mvc-grid");
    },

    bindEvents: function () {
        if (!this.cache.filterButton || !this.cache.clearButton || !this.cache.gridElement) return;

        this.cache.filterButton.addEventListener('click', () => {
            this.applyFilter();
        });

        this.cache.clearButton.addEventListener('click', () => {
            this.clearFilter();
        });
    },

    applyFilter: function () {
        const { gridElement, numberInput, channelInput } = this.cache;
        if (!gridElement) return;

        const grid = new MvcGrid(gridElement);
        grid.url.searchParams.set("number", numberInput?.value.trim() || "");
        grid.url.searchParams.set("WABANumber", channelInput?.value.trim() || "");
        grid.reload();
    },

    clearFilter: function () {
        const { gridElement, numberInput, channelInput } = this.cache;
        if (!gridElement) return;

        if (numberInput) numberInput.value = "";
        if (channelInput) channelInput.value = "";

        const grid = new MvcGrid(gridElement);
        grid.url.searchParams.set("number", "");
        grid.url.searchParams.set("WABANumber", "");
        grid.reload();
    }
};
