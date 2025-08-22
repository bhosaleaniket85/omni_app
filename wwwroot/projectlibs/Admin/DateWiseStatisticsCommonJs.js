
let flatpickrInstance = null;

document.addEventListener("DOMContentLoaded", () => {
    const firstTab = document.querySelector('#productTabs .nav-link');
    if (firstTab) {
        firstTab.classList.add("active");
        loadTabPartial(firstTab.dataset.tab);
    } else {
        document.getElementById("tab-content-holder").innerHTML = "<div class='alert alert-warning'>No product access available.</div>";
    }
});

function activateTab(button, tabId) {
    cleanupComponents();
    document.querySelectorAll('#productTabs .nav-link').forEach(el => el.classList.remove('active'));
    button.classList.add('active');
    loadTabPartial(tabId);
}

function loadTabPartial(tabId) {
    const container = document.getElementById("tab-content-holder");
    container.innerHTML = `<div class="d-flex justify-content-center align-items-center p-5"><div class="spinner-border text-primary" style="width: 3rem; height: 3rem;"></div></div>`;

    fetch(`/Admin/DateWiseStatistics/ChangeTabPannel?tabName=${tabId}`)
        .then(res => res.ok ? res.text() : Promise.reject())
        .then(html => {
            container.innerHTML = html;
            $("#dvDateRange").hide();
            setTimeout(initPartialComponents, 100);
        })
        .catch(() => container.innerHTML = "<div class='text-danger'>Error loading tab content.</div>");
}

function cleanupComponents() {
    if (flatpickrInstance) {
        flatpickrInstance.destroy();
        flatpickrInstance = null;
    }
}

function initPartialComponents() {
    document.querySelectorAll(".mvc-lookup").forEach(el => new MvcLookup(el));

    const input = document.querySelector("#dateRange");
    if (!input) return;

    if (input._flatpickr) input._flatpickr.destroy();

    flatpickrInstance = flatpickr(input, {
        mode: "range",
        dateFormat: "Y-m-d",
        altInput: true,
        altFormat: "Y-m-d",
        maxDate: "today",
        onChange: (dates, _, inst) => {
            if (dates.length === 2) {
                const diff = Math.ceil((dates[1] - dates[0]) / (1000 * 60 * 60 * 24));
                if (diff > 30) {
                    showNotification('danger', 'Please select a date range of 30 days or less.');
                    inst.clear();
                    clearFilterFields();
                    return;
                }

                const [from, to] = inst.altInput.value.split(' to ');
                document.getElementById('FilterFromDate').value = from;
                document.getElementById('FilterToDate').value = to;
            } else {
                clearFilterFields();
            }
        }
    });
}

function clearFilterFields() {
    document.getElementById('FilterFromDate').value = '';
    document.getElementById('FilterToDate').value = '';
    const resultContainer = document.getElementById("dvDateRange");
    if (resultContainer) resultContainer.innerHTML = "";
}


function getBasePath() {
    const tab = document.querySelector('#productTabs .nav-link.active')?.dataset.tab;
    return {
        sms: { path: '/SMS/DeliveryMIS', action: 'DeliveryInfoList' },
        rcs: { path: '/RCSMessage/DeliveryStatistics', action: 'StatisticsReport' },
        voice: { path: '/Voice/DeliveryStatistics', action: 'DeliveryStatisticsList' },
        ctc: { path: '/Voice/CtcDeliveryStatistics', action: 'CtcDeliveryStatisticsList' },
        tts: { path: '/Voice/TTSDeliveryStatistics', action: 'TTSDeliveryStatisticsList' }
    }[tab] || null;
}

function getFilterValues() {
    const from = $("#FilterFromDate").val();
    const to = $("#FilterToDate").val();
    const username = $(".mvc-lookup-input").val()?.trim();
    return { from, to, username };
}

function validateFilters({ from, to, username }) {
    const resultContainer = document.getElementById("dvDateRange");
    if (!from || !to) {
        showNotification('danger', 'Please select a date range.');
        resultContainer.innerHTML = "";
        return false;
    }
    if (!username) {
        showNotification('danger', 'Please select Username.');
        resultContainer.innerHTML = "";
        return false;
    }

    const dayDifference = Math.floor((new Date(to) - new Date(from)) / (1000 * 60 * 60 * 24));
    if (dayDifference > 30) {
        showNotification('danger', 'Please select a date range of 30 days or less.');
        resultContainer.innerHTML = "";
        return false;
    }

    return true;
}


$(document).on("click", function (e) {
    const $target = $(e.target);
    const activeTab = $("#productTabs .nav-link.active").data("tab");
    const base = getBasePath();
    const filters = getFilterValues();

    // 🔍 Filter
    if ($target.is("#btnFilter") || $target.closest("#btnFilter").length) {
        if (!validateFilters(filters)) return;
        $("#dvDateRange").show();
        if (activeTab === "rcs") {

            StatisticsData(filters);
        } else {
            const gridElement = document.querySelector(".mvc-grid");
            if (!gridElement) return showNotification('danger', 'Grid not found.');
            const grid = new MvcGrid(gridElement);

            ['startdate', 'enddate', 'fromdate', 'todate'].forEach(p => grid.url.searchParams.delete(p));
            if (activeTab === "voice" || activeTab === "ctc" || activeTab === "tts") {
                grid.url.searchParams.set("fromdate", filters.from);
                grid.url.searchParams.set("todate", filters.to);
            } else {
                grid.url.searchParams.set("startdate", filters.from);
                grid.url.searchParams.set("enddate", filters.to);
            }

            grid.url.searchParams.set("username", filters.username);
            grid.reload();
        }
    }

    // ⬇ Download
    if ($target.is("#downloadButton") || $target.closest("#downloadButton").length) {
        if (!validateFilters(filters) || !base) return;

        if (activeTab === "rcs") {
            RCSDownloadFile();
        } else {
            const isVoice = base.action === "DeliveryStatisticsList";
            if (isVoice) {
                const url = `${base.path}/ExportDeliveryStatistics?fromDate=${filters.from}&toDate=${filters.to}&usernames=${filters.username}`;

                fetch(url, {
                    method: 'GET',
                    headers: {
                        'X-Requested-With': 'XMLHttpRequest' // mark it as AJAX
                    }
                })
                    .then(response => {
                        if (response.ok && response.headers.get('Content-Type') === 'application/zip') {
                            // Proceed to actual download
                            window.location.href = url;
                            showNotification('success', 'Delivery statistics have been downloaded successfully.');
                        } else {
                            return response.text().then(text => {
                                // Optionally parse text for better error messaging
                                showNotification('danger', 'No data found or an error occurred.');
                            });
                        }
                    })
                    .catch(error => {
                        console.error('Download failed:', error);
                        showNotification('danger', 'Failed to download delivery statistics.');
                    });
            } else {
                const isCtc = base.action === "CtcDeliveryStatisticsList";
                const isTTS = base.action === "TTSDeliveryStatisticsList";
                const formData = new FormData();
                if (isCtc || isTTS) {
                    formData.append("fromdate", filters.from);
                    formData.append("todate", filters.to);
                } else {
                    formData.append("startDate", filters.from);
                    formData.append("endDate", filters.to);
                }           
                formData.append("username", filters.username);

                $.ajax({
                    url: `${base.path}/ExportCSV`,
                    type: 'POST',
                    data: formData,
                    processData: false,
                    contentType: false,
                    success: function (res) {
                        if (res.success) {
                            const blob = new Blob(
                                [Uint8Array.from(atob(res.fileContent), c => c.charCodeAt(0))],
                                { type: 'application/zip' }
                            );
                            const link = document.createElement('a');
                            link.href = URL.createObjectURL(blob);
                            link.download = res.fileName;
                            document.body.appendChild(link);
                            link.click();
                            document.body.removeChild(link);
                            showNotification('success', 'File downloaded successfully!');
                        } else {
                            showNotification('danger', 'No data found or an error occurred.');
                        }
                    },
                    error: () => showNotification('danger', 'No data found or an error occurred.')
                });
            }
        }
    }
});

// View Delivery Status
function ViewDelstatus(deliveryStatus, ReceivedDate) {
    const activeTab = $("#productTabs .nav-link.active").data("tab");
    const username = document.getElementById('UserName')?.value || '';
    sessionStorage.setItem('fromdate', ReceivedDate);
    sessionStorage.setItem('todate', ReceivedDate);
    sessionStorage.setItem('deliverystatus', deliveryStatus);

    const urlMap = {
        rcs: '/RCSMessage/DeliveryStatistics/DeliveryInfoList',
        sms: '/SMS/DeliveryMIS/DeliveryInfoList'
    };

    const url = urlMap[activeTab];
    if (!url) {
        showNotification('danger', 'Unknown tab selected.');
        return;
    }

    const query = $.param({
        FromDate: ReceivedDate,
        ToDate: ReceivedDate,
        DeliveryStatus: deliveryStatus,
        Username: username
    });

    window.open(`${url}?${query}`, '', 'width=1200,height=700,scrollbars=yes');
}

// RCS Related JS  
function StatisticsData({ from, to, username }) {
    $.post('/RCSMessage/DeliveryStatistics/StatisticsReport', { FromDate: from, ToDate: to, Username: username })
        .done(response => {
            $('#dvDateRange').html(response);
            if (response.success === false) {
                showNotification('danger', response.errorMessage);
            }
        })
        .fail(() => showNotification('danger', 'An error occurred while processing the request.'));
}

function RCSDownloadFile() {
    const table = document.getElementById("tblOptionList");
    if (!table || table.querySelectorAll("tr").length <= 1) {
        showNotification('danger', 'No data available to download.');
        return;
    }

    const csv = Array.from(table.querySelectorAll("tr")).map(row =>
        Array.from(row.querySelectorAll("td, th")).map(cell => cell.innerText).join(",")
    ).join("\n");

    const blob = new Blob([csv], { type: "text/csv" });
    const link = document.createElement("a");
    link.href = URL.createObjectURL(blob);
    link.download = "Delivery_Stats_Report.csv";
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);

    showNotification('success', 'File downloaded successfully!');
}

