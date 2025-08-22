
function clearForm($form) {
    $form.find(':input').val('');
    $form.find(':checkbox, :radio').prop('checked', false);
}
// $('#addServer').click(function () {
//     clearForm($("#AddOrEditForm"));
//     $('#mdlAddEditRCSAgent').modal('show');
// });
$(document).on('click', '#btnRCSAgentFilter', function () {
    const grid = new MvcGrid(document.querySelector("#RCSAgentsGrid .mvc-grid"));
	grid.url.searchParams.set("RCSAgentName", $('#FilterAgentName').val());
	grid.url.searchParams.set("AgentStatus", $('#FilterAgentStatus').val());
    grid.reload();
});

$(document).on('click', '#btnRCSAgentClear', function () {
	$('#FilterAgentName').val('');
	$('#FilterAgentStatus').val('');
    const grid = new MvcGrid(document.querySelector("#RCSAgentsGrid .mvc-grid"));
	grid.url.searchParams.set("RCSAgentName", '');
	grid.url.searchParams.set("AgentStatus", '');
    grid.reload();
});


function OnEditActoinClicked(id) {
	$('#staticBackdropLabel').text('Edit Agent'); // Set modal title

	$.ajax({
		url: '/RCSMessage/RCSAgents/GetRCsAgent',
		type: 'GET',
		data: { RCSAgentId: id }, // pass the ID to backend
		success: function (data) {
			// Inject the returned partial into the container
			$('#dvAddEditRCSAgent').html(data);

			// Show the modal (it must exist inside the partial)
			$('#mdlAddEditRCSAgent').modal('show');
		},
		error: function () {
			alert('Failed to load agent data.');
		}
	});
}

function OnDeleteActionClicked(id) {
	Swal.fire({
		title: 'Are you sure, You want to delete this record?',
		text: "You won't be able to revert this!",
		icon: 'warning',
		showCancelButton: true,
		confirmButtonColor: 'var(--ar-primary)',
		cancelButtonColor: 'var(--ar-danger)',
		confirmButtonText: 'Yes, delete it!'
	}).then((result) => {
		if (result.isConfirmed) {
			var url ='/RCSMessage/RCSAgents/DeleteAgent'

			$.ajax({
				url: url,
				type: "POST",
				data: { agentId: id },
				success: function (response) {
					if (response && response.startsWith("Success#")) {
						showNotification('success', response.split("#")[1]);
						const grid = new MvcGrid(document.querySelector("#RCSAgentsGrid .mvc-grid"));
						grid.reload();
					} else {
						showNotification('danger', response.split("#")[1] || "An error occurred.");
					}
				},
				error: function (xhr) {
					showNotification('danger', "Error: " + xhr.responseText);
				}
			});
		}
	});
}



async function OnDownloadActionClicked(agentId) {
    fetch(`/RCSMessage/RCSAgents/GetDownloadRCsAgent?rcsAgentId=${agentId}`)
        .then(response => response.text())
        .then(async html => {
            const parser = new DOMParser();
            const doc = parser.parseFromString(html, 'text/html');
            const imgTags = doc.querySelectorAll('img');

            // 🔍 Get agent name from table cell
            let agentName = 'AgentDetails';
            const nameElement = doc.querySelector('#agent-name'); // You must add id="agent-name" in your Razor <td>
            if (nameElement) {
                agentName = nameElement.textContent.trim().replace(/\s+/g, '_');
            }

            // ⬇️ Loop over all <img> tags
            for (let img of imgTags) {
                const src = img.getAttribute('src');

                if (src && !src.startsWith('data:')) {
                    try {
                        const absoluteUrl = window.location.origin + src;
                        const { base64, mimeType, width, height, sizeKB } = await fetchImageInfo(absoluteUrl);

                        const isLogo = src.includes('AgentLogo');
                        const isImage = src.includes('AgentImage');

                        let isValid = true;
                        let warning = '';

                        if (isImage) {
                            if (width !== 1440 || height !== 448 || sizeKB > 360) {
                                isValid = false;
                                warning = `⚠️ Agent Image must be 1440x448 and < 360KB (Got: ${width}x${height}, ${sizeKB}KB)`;
                            }
                        } else if (isLogo) {
                            if (width !== 224 || height !== 224 || sizeKB > 90) {
                                isValid = false;
                                warning = `⚠️ Agent Logo must be 224x224 and < 90KB (Got: ${width}x${height}, ${sizeKB}KB)`;
                            }
                        }

                        // Replace image src with base64
                        img.setAttribute('src', base64);

                        // Create download button
                        const downloadBtn = document.createElement('a');
                        downloadBtn.textContent = isImage ? '⬇️ Download Agent Image' : '⬇️ Download Agent Logo';
                        downloadBtn.className = 'download-btn';
                        downloadBtn.href = base64;
                        downloadBtn.setAttribute('download', isImage ? 'AgentImage.png' : 'AgentLogo.png');
                        img.parentElement.appendChild(downloadBtn);

                        if (!isValid) {
                            const warningEl = document.createElement('div');
                            warningEl.className = 'validation-warning';
                            warningEl.textContent = warning;
                            img.parentElement.appendChild(warningEl);
                        }
                    } catch (error) {
                        const errorEl = document.createElement('div');
                        errorEl.className = 'validation-warning';
                        errorEl.textContent = `⚠️ Image not found or could not be loaded. Skipped.`;
                        img.parentElement.appendChild(errorEl);
                        img.remove();
                    }
                }
            }

            const updatedHtml = doc.body.innerHTML;

            const fullHtml = `
                <html>
                    <head>
                        <meta charset="utf-8">
                        <title>Agent Details</title>
                        <style>
                            body {
                                font-family: 'Segoe UI', sans-serif;
                                margin: 30px;
                                background-color: #f8f9fa;
                                color: #333;
                            }
                            table {
                                width: 100%;
                                border-collapse: collapse;
                                box-shadow: 0 0 10px rgba(0,0,0,0.1);
                                background-color: #fff;
                            }
                            th, td {
                                border: 1px solid #ccc;
                                padding: 12px;
                                vertical-align: top;
                            }
                            th {
                                background-color: #f0f0f0;
                                font-weight: 600;
                                text-align: left;
                            }
                            img {
                                max-width: 100px;
                                height: auto;
                                display: block;
                                margin-top: 8px;
                            }
                            .download-btn {
                                display: inline-block;
                                margin-top: 8px;
                                padding: 6px 12px;
                                background-color: #007bff;
                                color: #fff;
                                text-decoration: none;
                                border-radius: 4px;
                                font-size: 12px;
                                transition: background 0.3s;
                            }
                            .download-btn:hover {
                                background-color: #0056b3;
                            }
                            .validation-warning {
                                margin-top: 6px;
                                font-size: 12px;
                                color: #d9534f;
                                font-weight: 500;
                            }
                        </style>
                    </head>
                    <body>
                        ${updatedHtml}
                    </body>
                </html>
            `;

            const blob = new Blob([fullHtml], { type: 'text/html' });
            const url = URL.createObjectURL(blob);

            const a = document.createElement('a');
            a.href = url;
            a.download = `${agentName}_Details.html`;

            setTimeout(() => {
                a.click();
                URL.revokeObjectURL(url);
            }, 100);
        })
        .catch(err => console.error("Error downloading agent data:", err));
}
async function fetchImageInfo(url) {
    const response = await fetch(url);
    if (!response.ok) throw new Error('Image not found');
    const blob = await response.blob();
    const sizeKB = Math.round(blob.size / 1024);
    const mimeType = blob.type;

    return new Promise((resolve, reject) => {
        const reader = new FileReader();
        reader.onloadend = () => {
            const base64 = reader.result;
            const img = new Image();
            img.onload = () => {
                resolve({
                    base64,
                    blob,
                    width: img.width,
                    height: img.height,
                    sizeKB,
                    mimeType
                });
            };
            img.onerror = reject;
            img.src = base64;
        };
        reader.onerror = reject;
        reader.readAsDataURL(blob);
    });
}


