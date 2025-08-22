const loadedScripts = new Set();

document.addEventListener("DOMContentLoaded", function () {
    const firstTab = document.querySelector('#productTabs .nav-link');
    if (firstTab) {
        firstTab.classList.add("active");
        const tabId = firstTab.dataset.tab;
        loadTabPartial(tabId);
    } else {
        document.getElementById("tab-content-holder").innerHTML = "<div class='alert alert-warning'>No product access available.</div>";
    }
});

function activateTab(button, tabId) {
    document.querySelectorAll('#productTabs .nav-link').forEach(el => el.classList.remove('active'));
    button.classList.add('active');
    loadTabPartial(tabId);
}

function loadTabPartial(tabId) {
    const url = `/Admin/SystemTraffic/ChangeTabPannel?tabName=${tabId}`;

    const container = document.getElementById("tab-content-holder");
    fetch(url)
        .then(res => {
            if (!res.ok) throw new Error();
            return res.text();
        })
        .then(html => {
            container.innerHTML = html;
            if (tabId === 'voice') {
                initDateRangePicker();
            }

            // 🟢 Reinitialize MvcGrid after loading partial
            if (typeof MvcGrid !== "undefined" && typeof MvcGrid.extend === "function") {
                MvcGrid.extend();
            }
        })
        .catch(() => {
            container.innerHTML = "<div class='text-danger'>Error loading tab content.</div>";
        });
}

(function () {
    $(document).off('click', '#btnShowTraffic').on('click', '#btnShowTraffic', function () {
        const fromDate = $("#FromDate").val().trim();
        if (fromDate === '') {
            showNotification('danger', 'Please choose a valid date.')
            return;
        }

        const activeTab = document.querySelector('#productTabs .nav-link.active')?.dataset.tab;
   $("#spinner").show();

        // Check if valid tab is selected
        if (!activeTab || !['sms', 'rcs'].includes(activeTab)) {
            showNotification('danger', 'Unknown tab selected.')
            return;
        }

        const gridElement = document.querySelector(".mvc-grid");
        if (!gridElement) {
            showNotification('danger', 'Grid not found.')
            return;
        }

        const grid = new MvcGrid(gridElement);

        // Clear existing date parameters
        ['startDate'].forEach(p => grid.url.searchParams.delete(p));

        // Set parameters based on tab (both SMS and RCS use startdate)
        if (activeTab === 'sms' || activeTab === 'rcs') {
            grid.url.searchParams.set("startDate", fromDate);
        }
        grid.reload();
    });
    $(document).on('change', '#FromDate', function () {
        $("#btnShowTraffic").prop('disabled', $(this).val() === '');
    });

    $("#btnShowTraffic").prop('disabled', $("#FromDate").val()=== '');
    $("#table_Container").hide();
})();

function ViewSentSmsReport(username) {
    const encodedUser = btoa(username);
    window.open('/Admin/SmsConfiguration/SentSMSReport?userName=' + encodeURIComponent(encodedUser), '', 'width=1250,height=700,scrollbars=yes');
}
