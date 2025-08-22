var mobile_item_selec = '';
var mobile_last_move = null;
var transform = '';
var editor = "";
var gNodeId = 0;
var startConnectionJson = "";
var flowBuilderApp = {
    init: function () {
        var id = document.getElementById("drawflow");
        var editor1 = new Drawflow(id);
        editor1.reroute = true;
        editor1.reroute_fix_curvature = true;
        editor1.force_first_input = false;

        exportdata = $("#_flowdata").val();
        //if(exportdata != ''){
        //editor1.drawflow = JSON.parse(exportdata);
        //}
        //const idMinimap = document.getElementById("minimap");
        //const zoom = 0.15;
        //const minimap = new DrawflowMinimap(idMinimap, editor1, zoom);


        editor1.start();
        if (exportdata != '') {
            editor1.import(JSON.parse(exportdata));
        }

        editor1.zoom_out();
        editor1.zoom_out();
        editor1.zoom_out();

        editor = editor1;
        var elements = document.getElementsByClassName('drag-drawflow');
        for (var i = 0; i < elements.length; i++) {
            elements[i].addEventListener('touchend', flowBuilderApp.drop, false);
            elements[i].addEventListener('touchmove', flowBuilderApp.positionMobile, false);
            elements[i].addEventListener('touchstart', flowBuilderApp.drag, false);
        }
        flowBuilderApp.nodeSelected();
        flowBuilderApp.nodeUnselected();
        flowBuilderApp.nodeRemoved();
        flowBuilderApp.nodeCreated();
        flowBuilderApp.connectionCreated();
        flowBuilderApp.connectionRemoved();
        flowBuilderApp.nodeMoved();
        flowBuilderApp.zoom();
        flowBuilderApp.translate();
        flowBuilderApp.addReroute();
        flowBuilderApp.removeReroute();
        $(".close-switcher").on("click", function () {
            $("#drawflow-right-panel").empty();
            $(".switcher-wrapper").removeClass("switcher-toggled");
        });
        //RIGHT CLICK EVENT HANDLER
        flowBuilderApp.connectionStart();
        flowBuilderApp.showRightClickMenu();
        flowBuilderApp.hideRightClickMenu();
        flowBuilderApp.ifRightMenuClick();

        $('.drawflow').bind('mousewheel', function (e) {
            if (e.originalEvent.wheelDelta / 120 > 0) {
                //console.log('scrolling up !');
                editor.zoom_out();
            }
            else {
                //console.log('scrolling down !');
                editor.zoom_in();
            }
        });
        if (exportdata != '') {
            flowBuilderApp.applyEvent();
        }
        //$(".drawflow").css("transform","translate(999px, 557px) scale(0.7)");
    },
    nodeCreated: function () {
        editor.on('nodeCreated', function (id) {
            //console.log("Node created " + id);
            //create new entry in db for new node first
            gNodeId = id;
            var flowId = $("#_hflowid").val();
            wait();
            $.ajaxSetup({ async: false });
            $.get("/create-node?nodeid=" + id + "&flowid=" + flowId, function (data) {
                if (data.trim() == true) {
                    flowBuilderApp.Export();
                    //checking if connection was initiated or not
                    if (startConnectionJson != '') {
                        if ($("#node-" + id + " .input_1").html() != undefined) {
                            editor.addConnection(startConnectionJson.output_id, id, startConnectionJson.output_class, 'input_1');
                        }
                        else {
                            startConnectionJson = "";
                        }
                    }
                }
                else if (data.trim() != false) {
                    getErrorMessage(data);
                    $("#node-" + id).remove();
                }
            })
            removeWait();
            //global event handling while creating node
            flowBuilderApp.applyEvent(id);
        })
    },
    applyEvent: function (id) {
        //console.log(id);
        if (id != undefined) {
            $("#node-" + id).on('mouseover', function () {
                $("#node-" + id + " .shortMenu").show();
            })
            $("#node-" + id).on('mouseout', function () {
                $("#node-" + id + " .shortMenu").hide();
            })
        }
        else {
            $(".drawflow-node").each(function () {
                var nodeid = $(this).attr("id");
                $("#" + nodeid).on('mouseover', function () {
                    $("#" + nodeid + " .shortMenu").show();
                })
                $("#" + nodeid).on('mouseout', function () {
                    $("#" + nodeid + " .shortMenu").hide();
                })
            })
        }
    },
    getUniqueId: function () {
        // Math.random should be unique because of its seeding algorithm.
        // Convert it to base 36 (numbers + letters), and grab the first 9 characters
        // after the decimal.
        return '_' + Math.random().toString(36).substr(2, 9);
    },
    nodeRemoved: function () {
        editor.on('nodeRemoved', function (id) {
            console.log("Node removed " + id);
            flowBuilderApp.deleteNode(id);
        })
    },
    nodeSelected: function () {
        editor.on('nodeSelected', function (id) {
            console.log("Node selected " + id);
            gNodeId = id;
            $(".connection > .main-path").removeClass("boldConnections");
            $(".node_in_node-" + id + " > .main-path").addClass("boldConnections");
            $(".node_out_node-" + id + " > .main-path").addClass("boldConnections");
        })
    },
    nodeUnselected: function () {
        editor.on('nodeUnselected', function (id) {
            console.log("Node nodeUnselected " + id);
            //gNodeId = id;
            $(".connection > .main-path").removeClass("boldConnections");
        })
    },
    connectionCreated: function () {
        editor.on('connectionCreated', function (connection) {
            //console.log('Connection created');
            //console.log(connection.input_id);
            var fromNodeId = connection.output_id;
            var toNodeId = connection.input_id;
            var fromOptionId = connection.output_class;
            var toOptionId = connection.input_class;
            var flowId = $("#_hflowid").val();
            wait();
            if (fromNodeId != '' && toNodeId != '' && fromOptionId != '' && toOptionId != '') {
                $.ajaxSetup({ async: false });
                $.get("/create-connection?flowid=" + flowId + "&fromNodeId=" + fromNodeId + "&toNodeId=" + toNodeId + "&fromOptionId=" + fromOptionId + "&toOptionId=" + toOptionId, function (data) {
                    if (data.trim() == true) {
                        flowBuilderApp.Export();
                    }
                    else {
                        editor.removeSingleConnection(fromNodeId, toNodeId, fromOptionId, toOptionId);
                        getErrorMessage("Something went wrong");
                    }
                    removeWait();
                })
            }
            else {
                editor.removeSingleConnection(fromNodeId, toNodeId, fromOptionId, toOptionId);
                getErrorMessage("Something went wrong, please refresh the window and try again");
            }

        })
    },
    connectionRemoved: function () {
        editor.on('connectionRemoved', function (connection) {
            console.log('Connection removed');
            //console.log(connection);
            var fromNodeId = connection.output_id;
            var toNodeId = connection.input_id;
            var fromOptionId = connection.output_class;
            var toOptionId = connection.input_class;
            var flowId = $("#_hflowid").val();
            wait();
            $.ajaxSetup({ async: false });
            $.get("/delete-connection?flowid=" + flowId + "&fromNodeId=" + fromNodeId + "&toNodeId=" + toNodeId + "&fromOptionId=" + fromOptionId + "&toOptionId=" + toOptionId, function (data) {
                if (data.trim() == true) {
                    if ($("#_recordId").val() == undefined) {
                        flowBuilderApp.Export();
                    }
                }
                else {
                    ;//getErrorMessage("Something went wrong");
                }
            });
            removeWait();
        })
    },
    nodeMoved: function () {
        editor.on('nodeMoved', function (id) {
            //console.log("Node moved " + id);
        })
    },
    zoom: function () {
        editor.on('zoom', function (zoom) {
            //console.log('Zoom level ' + zoom);
        })
    },
    translate: function () {
        editor.on('translate', function (position) {
            //console.log('Translate x:' + position.x + ' y:'+ position.y);
        })
    },
    addReroute: function () {
        editor.on('addReroute', function (id) {
            console.log("Reroute added " + id);
        })
    },
    removeReroute: function () {
        editor.on('removeReroute', function (id) {
            console.log("Reroute removed " + id);
        })
    },
    positionMobile: function (ev) {
        mobile_last_move = ev;
    },
    allowDrop: function (ev) {
        ev.preventDefault();
    },
    drag: function (ev) {
        startConnectionJson = "";
        if (ev.type === "touchstart") {
            mobile_item_selec = ev.target.closest(".drag-drawflow").getAttribute('data-node');
        } else {
            ev.dataTransfer.setData("node", ev.target.getAttribute('data-node'));
        }
    },
    drop: function (ev) {
        if (ev.type === "touchend") {
            var parentdrawflow = document.elementFromPoint(mobile_last_move.touches[0].clientX, mobile_last_move.touches[0].clientY).closest("#drawflow");
            if (parentdrawflow != null) {
                flowBuilderApp.addNodeToDrawFlow(mobile_item_selec, mobile_last_move.touches[0].clientX, mobile_last_move.touches[0].clientY);
            }
            mobile_item_selec = '';
        } else {
            ev.preventDefault();
            var data = ev.dataTransfer.getData("node");
            flowBuilderApp.addNodeToDrawFlow(data, ev.clientX, ev.clientY);
        }

    },
    addNodeToDrawFlow: function (name, pos_x, pos_y, inputoutput) {
        if (editor.editor_mode === 'fixed') {
            return false;
        }
        pos_x = pos_x * (editor.precanvas.clientWidth / (editor.precanvas.clientWidth * editor.zoom)) - (editor.precanvas.getBoundingClientRect().x * (editor.precanvas.clientWidth / (editor.precanvas.clientWidth * editor.zoom)));
        pos_y = pos_y * (editor.precanvas.clientHeight / (editor.precanvas.clientHeight * editor.zoom)) - (editor.precanvas.getBoundingClientRect().y * (editor.precanvas.clientHeight / (editor.precanvas.clientHeight * editor.zoom)));
        var input = 1;
        var output = 1;
        if (inputoutput == undefined) {
            output = 1;
        }
        else {
            input = 1;
        }
        switch (name) {
            case 'sendAMessage':
                var id = flowBuilderApp.getUniqueId();

                var sendAMessage = `
            <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowBuilderApp.showSendAMessageForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowBuilderApp.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
				<a href="javascript:void(0)" id="copy`+ id + `" onclick="flowBuilderApp.copyNode(this.id,'sendAMessage')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                <a href="javascript:void(0)" id="set`+ id + `" onclick="flowBuilderApp.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
            </div>
            <div>
                <div class="startnode" title="Start node">Start</div>
                <div class="title-box"><i class="bx bx-message-square-detail font-13"></i>&nbsp;Messages</div>
                <div class="box"></div>
            </div>
            `;
                editor.addNode('sendAMessage', input, output, pos_x, pos_y, 'sendAMessage', {}, sendAMessage);
                break;
            case 'askQuestionMessage':
                var id = flowBuilderApp.getUniqueId();

                var askQuestionMessage = `
            <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowBuilderApp.showAskSendAMessageForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowBuilderApp.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
				<a href="javascript:void(0)" id="copy`+ id + `" onclick="flowBuilderApp.copyNode(this.id,'askQuestionMessage')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                <a href="javascript:void(0)" id="set`+ id + `" onclick="flowBuilderApp.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
            </div>
            <div>
                <div class="startnode" title="Start node">Start</div>
                <div class="title-box"><i class="bx bx-message-square-detail font-13"></i>&nbsp;Question Messages</div>
                <div class="box"></div>
            </div>
            `;
                editor.addNode('askQuestionMessage', input, output, pos_x, pos_y, 'askQuestionMessage', {}, askQuestionMessage);
                break;
            case 'askQuestionButton':
                var id = flowBuilderApp.getUniqueId();
                var askQuestionButton = `
                <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                    <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowBuilderApp.showButtonForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                    <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowBuilderApp.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
					<a href="javascript:void(0)" id="copy`+ id + `" onclick="flowBuilderApp.copyNode(this.id,'askQuestionButton')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                    <a href="javascript:void(0)" id="set`+ id + `" onclick="flowBuilderApp.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
                </div>
                <div>
                <div class="startnode" title="Start node">Start</div>
                    <div class="title-box"><i class="bx bx-list-ul font-13"></i>&nbsp;Button</div>
                    <div class="box">
                        <div class="button-contents">
                            <div class="button-header-text"></div>
                            <div class="button-body-text">Ask a question here</div>
                            <div class="button-footer-text"></div>
                            <div class="button-btn-text">Answer 1</div>
                            <div class="button-btn-text item-hide"></div>
                            <div class="button-btn-text item-hide"></div>
                        </div>
                    </div>
                </div>
                `
                editor.addNode('askQuestionButton', input, output, pos_x, pos_y, 'askQuestionButton', {}, askQuestionButton);
                break;
            case 'askQuestionList':
                var id = flowBuilderApp.getUniqueId();
                var askQuestionList = `
            <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowBuilderApp.showListForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowBuilderApp.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
				<a href="javascript:void(0)" id="copy`+ id + `" onclick="flowBuilderApp.copyNode(this.id,'askQuestionList')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                <a href="javascript:void(0)" id="set`+ id + `" onclick="flowBuilderApp.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
            </div>
            <div>
                <div class="startnode" title="Start node">Start</div>
                <div class="title-box"><i class="bx bx-list-check font-13"></i>&nbsp;List</div>
                <div class="box">
                    <div class="button-contents">
                        <div class="list-header-text"></div>
                        <div class="list-body-text">Ask a question here</div>
                        <div class="list-footer-text"></div>
                        <div class="list-btn-menu">Menu here</div>
                        <div class="list-section" id="section_1">
                            <div class="list-section-text">Section</div>
                            <div class="list-row">
                                <div class="list-btn-text">Default row</div>
                                <div class="list-description-text" id="desc1"></div>
                            </div>
                        </div>
                    </div>
                </div>
            </div>
            `
                editor.addNode('askQuestionList', input, output, pos_x, pos_y, 'askQuestionList', {}, askQuestionList);
                break;
            case 'setCondition':
                var id = flowBuilderApp.getUniqueId();
                var setCondition = `
                <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                    <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowBuilderApp.showConditionForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                    <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowBuilderApp.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
					<a href="javascript:void(0)" id="copy`+ id + `" onclick="flowBuilderApp.copyNode(this.id,'setCondition')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                    <a href="javascript:void(0)" id="set`+ id + `" onclick="flowBuilderApp.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
                </div>
                <div>
                    <div class="startnode" title="Start node">Start</div>
                    <div class="title-box"><i class="bx bx-vector font-13"></i>&nbsp;Condition</div>
                    <div class="box">This is a condition content</div>
                </div>
                `
                editor.addNode('setCondition', input, 2, pos_x, pos_y, 'setCondition', {}, setCondition);
                break;

            case 'setMultiCondition':
                var id = flowBuilderApp.getUniqueId();
                var setMultiCondition = `
                <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                    <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowBuilderApp.showMultiConditionForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                    <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowBuilderApp.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
					<a href="javascript:void(0)" id="copy`+ id + `" onclick="flowBuilderApp.copyNode(this.id,'setCondition')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                    <a href="javascript:void(0)" id="set`+ id + `" onclick="flowBuilderApp.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
                </div>
                <div>
                    <div class="startnode" title="Start node">Start</div>
                    <div class="title-box"><i class="bx bx-vector font-13"></i>&nbsp;Multi Condition</div>
                    <div class="box">
                        <div class="button-contents">
                            <div id="multiconditionChild">
                                <div class="button-btn-text" id="multiconditioncode1">Default</div>
                            </div>
                            <div class="button-btn-text false" id="conditioncodendfalse">False</div>
                        </div>
                    </div>
                </div>
                `
                editor.addNode('setMultiCondition', input, 2, pos_x, pos_y, 'setMultiCondition', {}, setMultiCondition);
                break;

            case 'setQuestion':
                var id = flowBuilderApp.getUniqueId();
                var setQuestion = `
                <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                    <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowBuilderApp.showQuestionForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                    <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowBuilderApp.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
					<a href="javascript:void(0)" id="copy`+ id + `" onclick="flowBuilderApp.copyNode(this.id,'setQuestion')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                    <a href="javascript:void(0)" id="set`+ id + `" onclick="flowBuilderApp.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
                </div>
                <div>
                    <div class="startnode" title="Start node">Start</div>
                    <div class="title-box"><i class="bx bx-file font-13"></i>&nbsp;Question</div>
                    <div class="box"><div class="button-contents"><div class="question-text"></div></div></div>
                </div>
                `
                editor.addNode('setQuestion', input, output, pos_x, pos_y, 'setQuestion', {}, setQuestion);
                break;
            case 'setWebhook':
                var id = flowBuilderApp.getUniqueId();
                var setWebhook = `
                <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                    <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowBuilderApp.showWebhookForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                    <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowBuilderApp.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
					<a href="javascript:void(0)" id="copy`+ id + `" onclick="flowBuilderApp.copyNode(this.id,'setWebhook')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                    <a href="javascript:void(0)" id="set`+ id + `" onclick="flowBuilderApp.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
                </div>
                <div>
                    <div class="startnode" title="Start node">Start</div>
                    <div class="title-box"><i class="bx bx-link-alt font-13"></i>&nbsp;Webhook</div>
                    <div class="box">
                        <div class="button-contents">
                            <div class="webhook-text"></div>

                        </div>
                    </div>
                </div>
                `
                editor.addNode('setQuestion', input, output, pos_x, pos_y, 'setWebhook', {}, setWebhook);
                break;

            case 'setLiveChat':
                var id = flowBuilderApp.getUniqueId();
                var setLiveChat = `
                <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                    <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowBuilderApp.showLiveChatForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                    <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowBuilderApp.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
                    <a href="javascript:void(0)" id="copy`+ id + `" onclick="flowBuilderApp.copyNode(this.id,'setLiveChat')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                    <a href="javascript:void(0)" id="set`+ id + `" onclick="flowBuilderApp.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
                </div>
                <div>
                    <div class="startnode" title="Start node">Start</div>
                    <div class="title-box"><i class="bx bx-user font-13"></i>&nbsp;Live agent</div>
                    <div class="box">
                        <div class="button-contents">
                            <div class="livechat-text"></div>

                        </div>
                    </div>
                </div>
                `
                editor.addNode('setLiveChat', input, 0, pos_x, pos_y, 'setLiveChat', {}, setLiveChat);
                break;

            case 'setWhatsappPayment':
                var id = flowBuilderApp.getUniqueId();
                var setWhatsappPayment = `
                <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                    <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowBuilderApp.showsetWhatsappPaymentForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                    <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowBuilderApp.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
                    <a href="javascript:void(0)" id="copy`+ id + `" onclick="flowBuilderApp.copyNode(this.id,'setWhatsappPayment')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                    <a href="javascript:void(0)" id="set`+ id + `" onclick="flowBuilderApp.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
                </div>
                <div>
                    <div class="startnode" title="Start node">Start</div>
                    <div class="title-box"><i class="bx bxs-dollar-circle font-13"></i>&nbsp;WA Payment</div>
                    <div class="box">
                        <div class="button-contents">
                            <div class="whatsapppayment-text"></div>

                        </div>
                    </div>
                </div>
                `
                editor.addNode('setWhatsappPayment', input, 0, pos_x, pos_y, 'setLiveChat', {}, setWhatsappPayment);
                break;

            case 'setCatalogue':
                var id = flowBuilderApp.getUniqueId();
                var setCatalogue = `
            <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowBuilderApp.showCatalogForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowBuilderApp.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
				<a href="javascript:void(0)" id="copy`+ id + `" onclick="flowBuilderApp.copyNode(this.id,'setCatalogue')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                <a href="javascript:void(0)" id="set`+ id + `" onclick="flowBuilderApp.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
            </div>
            <div>
                <div class="startnode" title="Start node">Start</div>
                <div class="title-box"><i class="bx bxs-cart-add font-13"></i>&nbsp;Catalogue</div>
                <div class="box">
                    <div class="button-contents">
                        <div class="catalog-product-type-text"></div>
                        <div class="catalog-header-text"></div>
                        <div class="catalog-body-text"></div>
                        <div class="catalog-footer-text"></div>

                        <div class="catalog-section" id="section_1">
                            <div class="catalog-section-text"></div>
                            <div class="catalog-section-text"></div>
                            <div class="catalog-section-text"></div>
                            <div class="catalog-section-text"></div>
                            <div class="catalog-section-text"></div>
                        </div>
                    </div>
                </div>
            </div>
            `
                editor.addNode('setCatalogue', input, output, pos_x, pos_y, 'setWebhook', {}, setCatalogue);
                break;
            case 'setCataloguePayment':
                var id = flowBuilderApp.getUniqueId();
                var setCataloguePayment = `
            <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowBuilderApp.showCatalogPaymentForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowBuilderApp.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
				<a href="javascript:void(0)" id="copy`+ id + `" onclick="flowBuilderApp.copyNode(this.id,'setCataloguePayment')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                <a href="javascript:void(0)" id="set`+ id + `" onclick="flowBuilderApp.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
            </div>
            <div>
                <div class="startnode" title="Start node">Start</div>
                <div class="title-box"><i class="bx bxs-dollar-circle font-13"></i>&nbsp;Catalogue Payment</div>
                <div class="box">
                    <div class="button-contents">
                        <div class="catalog-payment-type-text"></div>
                        <div class="catalog-payment-header-text"></div>
                        <div class="catalog-payment-body-text"></div>
                        <div class="catalog-payment-footer-text"></div>
                    </div>
                </div>
            </div>
            `
                editor.addNode('setCataloguePayment', input, 0, pos_x, pos_y, 'setWebhook', {}, setCataloguePayment);
                break;
            case 'sendWhatsappTemplate':
                var id = flowBuilderApp.getUniqueId();
                var sendWhatsappTemplate = `
            <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowBuilderApp.showsendWhatsappTemplateForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowBuilderApp.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
				<a href="javascript:void(0)" id="copy`+ id + `" onclick="flowBuilderApp.copyNode(this.id,'sendWhatsappTemplate')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                <a href="javascript:void(0)" id="set`+ id + `" onclick="flowBuilderApp.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
            </div>
            <div>
                <div class="startnode" title="Start node">Start</div>
                <div class="title-box"><i class="bx bx-whatsapp font-13"></i>&nbsp;Whatsapp Template</div>
                <div class="box">
                    <div class="message"></div>
                    <div class="button-contents"></div>
                </div>
            </div>
            `;
                editor.addNode('sendWhatsappTemplate', input, output, pos_x, pos_y, 'setQuestion', {}, sendWhatsappTemplate);
                break;

            default:
        }
    },
    connectionStart: function () {
        editor.on('connectionStart', function (connections) {
            //console.log(connections);
            startConnectionJson = connections;
        })
    },
    showRightClickMenu: function () {
        /*editor.on("contextmenu",function(event){
            event.preventDefault();
            // Show contextmenu
            $(".custom-menu").finish().toggle(100).
            // In the right position (the mouse)
            css({
                top: event.pageY-110 + "px",
                left: event.pageX + "px"
            });
            //console.log("pageY: "+event.pageY,"pageX: "+event.pageX)
        })*/
        editor.on('connectionCancel', function (event) {
            if (event) {
                var e = window.event;
                $(".custom-menu").finish().toggle(100).
                    // In the right position (the mouse)
                    css({
                        top: e.pageY - 110 + "px",
                        left: e.pageX + "px"
                    });
            }
        })
    },
    hideRightClickMenu: function () {
        // If the document is clicked somewhere
        $(document).bind("mousedown", function (e) {
            // If the clicked element is not the menu
            if (!$(e.target).parents(".custom-menu").length > 0) {
                // Hide it
                $(".custom-menu").hide(100);
            }
        });
    },
    ifRightMenuClick: function () {
        // If the menu element is clicked
        $(".custom-menu li").click(function (event) {
            // This is the triggered action name
            //console.log("pageY: "+event.pageY,"pageX: "+event.pageX)
            switch ($(this).attr("data-action")) {
                // A case for each action. Your actions here
                case "sendAMessage": flowBuilderApp.addNodeToDrawFlow('sendAMessage', event.pageX, event.pageY, true); break;
                case "askQuestionMessage": flowBuilderApp.addNodeToDrawFlow('askQuestionMessage', event.pageX, event.pageY, true); break;
                case "askQuestionButton": flowBuilderApp.addNodeToDrawFlow('askQuestionButton', event.pageX, event.pageY, true); break;
                case "askQuestionList": flowBuilderApp.addNodeToDrawFlow('askQuestionList', event.pageX, event.pageY, true); break;
                case "setCondition": flowBuilderApp.addNodeToDrawFlow('setCondition', event.pageX, event.pageY, true); break;
                case "setMultiCondition": flowBuilderApp.addNodeToDrawFlow('setMultiCondition', event.pageX, event.pageY, true); break;
                case "setQuestion": flowBuilderApp.addNodeToDrawFlow('setQuestion', event.pageX, event.pageY, true); break;
                case "setWebhook": flowBuilderApp.addNodeToDrawFlow('setWebhook', event.pageX, event.pageY, true); break;
                case "setLiveChat": flowBuilderApp.addNodeToDrawFlow('setLiveChat', event.pageX, event.pageY, true); break;
                case "setWhatsappPayment": flowBuilderApp.addNodeToDrawFlow('setWhatsappPayment', event.pageX, event.pageY, true); break;
                case "setCatalogue": flowBuilderApp.addNodeToDrawFlow('setCatalogue', event.pageX, event.pageY, true); break;
                case "setCataloguePayment": flowBuilderApp.addNodeToDrawFlow('setCataloguePayment', event.pageX, event.pageY, true); break;
                case "sendWhatsappTemplate": flowBuilderApp.addNodeToDrawFlow('sendWhatsappTemplate', event.pageX, event.pageY, true); break;
            }
            // Hide it AFTER the action was triggered
            $(".custom-menu").hide(100);
        });
    },
    //FORM FUNCTIONALITY
    //SEND MESSAGE
    showSendAMessageForm: function (id) {
        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        wait();
        $.get("/show-flow-builder-send-message-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
            removeWait();
        })
    },
    showAskSendAMessageForm: function (id) {
        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        wait();
        $.get("/show-flow-builder-send-message-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
            removeWait();
        })
    },
    //ASK QUESTION BUTTON
    showButtonForm: function (id) {
        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        wait();
        $.get("/show-flow-builder-question-button-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
            removeWait();
        })
    },
    //LIST
    showListForm: function (id) {
        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        wait();
        $.get("/show-flow-builder-question-list-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
            removeWait();
        })
    },
    //SET CONDITION
    showConditionForm: function (id) {
        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        wait();
        $.get("/show-flow-builder-condition-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
            removeWait();
        })
    },
    //Multi condition form
    showMultiConditionForm: function (id) {
        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        wait();
        $.get("/show-flow-builder-multi-condition-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
            removeWait();
        })
    },
    //Question
    showQuestionForm: function (id) {
        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        wait();
        $.get("/show-flow-builder-question-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
            removeWait();
        })
    },
    //WEBHOOK
    showWebhookForm: function (id) {
        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        wait();
        $.get("/show-flow-builder-webhook-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
            removeWait();
        })
    },
    //LIVE CHAT FORM
    showLiveChatForm: function (id) {
        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        wait();
        $.get("/show-flow-builder-live-chat-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
            removeWait();
        })
    },
    //WhatsappPayment
    showsetWhatsappPaymentForm: function (id) {
        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        wait();
        $.get("/show-flow-builder-whatsapp-payment-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
            removeWait();
        })
    },
    //CATALOG FORM
    showCatalogForm: function (id) {
        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        wait();
        $.get("/show-flow-builder-catalog-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
            removeWait();
        })
    },
    showCatalogPaymentForm: function (id) {
        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        wait();
        $.get("/show-flow-builder-catalog-payment-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
            removeWait();
        })
    },
    showsendWhatsappTemplateForm: function (id) {
        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        wait();
        $.get("/show-whatsapp-template-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
            removeWait();
        })
    },
    deleteNode: function (id) {
        var requestNodeId = (id > 0) ? "node-" + id : $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        if (id > 0) {
            $.get("/delete-node?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
                if (data.trim() == true) {
                    if ($(".switcher-wrapper").hasClass("switcher-toggled") == true) {
                        $(".switcher-wrapper").toggleClass("switcher-toggled");
                        $("#drawflow-right-panel").html('');
                    }
                    flowBuilderApp.Export();
                }
            })
        }
        else {
            getConfirmation("Do you want to delete this node?", function () {
                $.get("/delete-node?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
                    if (data.trim() == true) {
                        editor.removeNodeId(requestNodeId);
                        if ($(".switcher-wrapper").hasClass("switcher-toggled") == true) {
                            $(".switcher-wrapper").toggleClass("switcher-toggled");
                            $("#drawflow-right-panel").html('');
                        }
                        flowBuilderApp.Export();
                    }
                })
            })
        }
    },
    setStartNode: function (id) {
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        var removeFlagParentId = "";
        getConfirmation("Do you want to set this node as start node?", function () {
            $.get("/set-start-node?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
                wait();
                if (data.trim() == true) {
                    $(".drawflow-node .startnode").each(function () {
                        if ($(this).hasClass("active")) {
                            removeFlagParentId = $(this).parent().parent().parent().attr('id');
                            $(this).removeClass("active");
                        }
                    })
                    $("#" + requestNodeId + " .startnode").addClass("active");
                    var nodes = requestNodeId.split("-");
                    var nodeid = nodes[1];
                    var html = $("#" + requestNodeId + " .drawflow_content_node").html();
                    //removeFlag
                    if (removeFlagParentId != '') {
                        var nodes2 = removeFlagParentId.split("-");
                        var nodeid2 = nodes2[1];
                        var html2 = $("#" + removeFlagParentId + " .drawflow_content_node").html();
                        editor.drawflow.drawflow.Home.data[nodeid2].html = html2;
                    }
                    editor.drawflow.drawflow.Home.data[nodeid].html = html;
                    flowBuilderApp.Export();
                }
                else {
                    getErrorMessage("Before making this node as start node please save it through the edit button");
                }
                removeWait();
            })
        })
    },
    copyNode: function (id, type) {
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        var leftPos = $("#" + requestNodeId).css('left');
        var topPos = $("#" + requestNodeId).css('top');
        startConnectionJson = "";
        getConfirmation("Do you want to copy this node?", function () {
            flowBuilderApp.addNodeToDrawFlow(type, leftPos, topPos, true);
            setTimeout(() => {
                $.get("/copy-node?nodeid=" + requestNodeId + "&flowid=" + flowId + "&newNodeId=" + gNodeId, function (data) {
                    if (data.trim() == true) {
                        var counter = 0;
                        $("#" + requestNodeId + " .output").each(function (counter) {
                            counter++;
                            if (counter > 1) {
                                if (type != 'setCondition') {
                                    editor.addNodeOutput(gNodeId);
                                }
                            }
                        });
                        var html = "<div>" + $("#" + requestNodeId + " .drawflow_content_node div:eq(1)").html() + "</div>";
                        var newHtml = '<div class="btn-group shortMenu" role="group" aria-label="Basic example" style="display: none;">' + $("#node-" + gNodeId + " .drawflow_content_node div:eq(0)").html() + '</div>';
                        var filterHtml = newHtml + html;
                        var pattern = new RegExp(requestNodeId + "_", "g");
                        filterHtml = filterHtml.replace(pattern, "node-" + gNodeId + "_");
                        filterHtml = filterHtml.replace('startnode active', 'startnode');
                        editor.drawflow.drawflow.Home.data[gNodeId].html = filterHtml;
                        $("#node-" + gNodeId + " .drawflow_content_node").html(filterHtml);
                        $("#node-" + gNodeId + " .title-box .nodeidclass").remove();
                        gNodeId = 0;
                        flowBuilderApp.Export();
                    }
                })
            }, 1000);

        })
    },
    addNodeOutput: function () {
        console.log("handling node :" + gNodeId);
        editor.addNodeOutput(gNodeId);
        //editor.updateConnectionNodes("node-"+gNodeId);
    },
    updateNodeDataById: function (nodeId) {

    },
    updateNodeHtmlById: function (nodeId) {
        //editor.drawflow.drawflow.Home.data[globalNodeId].html
        //editor.addNodeOutput(nodeId)
        //editor.addNodeInput(id)
    },
    updateOutputNodeByIdForMessage: function (nodeId, counter, type) {
        console.log(nodeId);
        switch (type) {
            case "Message":
                var html = `<div class="message_text" id="message-text` + counter + `"></div>`;
                $("#" + nodeId + " .box").append(html);
                break;
            case "Image":
                var html = `<div class="image-content" id="image_content` + counter + `"><div class="image-preview"><img src="/assets/images/icons/media-sample.jpg" height="90px"></div><div class="imessage_text" id="imessage-text` + counter + `"></div></div>`;
                $("#" + nodeId + " .box").append(html);
                break;
            case "Document":
                var html = `<div class="document-content" id="document_content` + counter + `"><div class="document-preview"><img src="/assets/images/icons/Pdf.png" height="150px"></div></div>`;
                $("#" + nodeId + " .box").append(html);
                break;
        }
    },
    removeOutputNodeByIdForMessage: function (nodeId, mId, type) {
        //console.log(mId);
        switch (type) {
            case "Message":
                $("#" + nodeId + " #message-text" + mId).remove();
                break;
            case "Image":
                $("#" + nodeId + " #image_content" + mId).remove();
                break;
            case "Document":
                $("#" + nodeId + " #document_content" + mId).remove();
                break;
        }

    },
    updateOutputNodeByIdForQuestion: function (nodeId, counter) {
        var nodes = nodeId.split("-");
        var nodeid = parseInt(nodes[1]);
        var theValue = $("#variant0").val();
        var _counter = $("#_counter").val();
        if (theValue != '') {
            var html = `<div class="button-btn-text" id="variantnd` + counter + `">` + theValue + `</div>`;
            $("#" + nodeId + " .button-contents").append(html);
            if (counter > 1) {
                if ($("#" + nodeId + " .output").length < _counter) {
                    editor.addNodeOutput(nodeid);
                }
            }
            $("#variant0").val("");
        }
    },
    removeOutputNodeByIdForQuestion: function (nodeId, counter) {
        //console.log(nodeId);
        var nodes = nodeId.split("-");
        var nodeid = nodes[1];
        var _counter = $("#_counter").val();
        $("#" + nodeId + " #variantnd" + counter).remove();
        if (_counter > 0) {
            if ($("#" + nodeId + " .output").length > _counter) {
                editor.removeNodeOutput(nodeid, "output_" + _counter);
            }
        }
    },
    updateOutputNodeByIdForButton: function (nodeId, counter) {
        console.log(nodeId);
        var nodes = nodeId.split("-");
        var nodeid = parseInt(nodes[1]);
        var subcounter = counter - 1;
        $("#" + nodeId + " .button-btn-text:eq(" + subcounter + ")").removeClass("item-hide");
        $("#button_text" + counter).trigger("keyup");
        //console.log(nodeid);
        if ($("#" + nodeId + " .output").length < counter) {
            editor.addNodeOutput(nodeid);
        }
    },
    removeOutputNodeByIdForButton: function (nodeId, counter) {
        console.log(nodeId);
        var nodes = nodeId.split("-");
        var nodeid = nodes[1];
        var subcounter = counter + 1;
        $("#" + nodeId + " .button-btn-text:eq(" + counter + ")").empty().addClass("item-hide");
        if ($("#" + nodeId + " .output").length > counter) {
            editor.removeNodeOutput(nodeid, "output_" + subcounter);
        }
    },
    updateOutputNodeByIdForWebhook: function (nodeId, counter) {
        var nodes = nodeId.split("-");
        var nodeid = parseInt(nodes[1]);
        var theValue = $("#responsecode0").val();
        if (theValue != '') {
            var html = `<div class="button-btn-text" id="responsecodend` + counter + `">` + theValue + `</div>`;
            $("#" + nodeId + " .button-contents").append(html);
            if (counter > 1) {
                if ($("#" + nodeId + " .output").length < counter) {
                    editor.addNodeOutput(nodeid);
                }
            }
            $("#responsecode0").val("");
        }
    },
    removeOutputNodeByIdForWebhook: function (nodeId, counter) {
        //console.log(nodeId);
        var nodes = nodeId.split("-");
        var nodeid = nodes[1];
        var _counter = $("#_counter").val();
        $("#" + nodeId + " #responsecodend" + counter).remove();
        if (_counter > 0) {
            if ($("#" + nodeId + " .output").length > _counter) {
                editor.removeNodeOutput(nodeid, "output_" + _counter);
            }
        }
    },
    updateOutputNodeByIdForMultiCondition: function (nodeId, counter) {
        var nodes = nodeId.split("-");
        var nodeid = parseInt(nodes[1]);
        var theValue = $("#compaire_text" + counter).val();
        if (theValue != '') {
            var html = `<div class="button-btn-text" id="multiconditioncode` + counter + `">` + theValue + `</div>`;
            $("#" + nodeId + " .button-contents #multiconditionChild").append(html);
            if (counter > 1) {
                //if($("#"+nodeId+" .output").length < counter){}
                editor.addNodeOutput(nodeid);
            }
        }
    },
    removeOutputNodeByIdForMultiCondition: function (nodeId, counter) {
        //console.log(nodeId);
        var nodes = nodeId.split("-");
        var nodeid = nodes[1];
        var _counter = $("#_counter").val();
        $("#" + nodeId + " #multiconditioncode" + counter).remove();
        if (_counter > 0) {
            //if($("#"+nodeId+" .output").length > _counter){}
            editor.removeNodeOutput(nodeid, "output_" + _counter);
        }
    },
    updateOutputNodeByIdForList: function (nodeId, sectionid, rowid, type) {
        var section_id = sectionid - 1;
        var nodes = nodeId.split("-");
        var nodeid = nodes[1];
        //console.log("rowid:"+rowid+"nodeId"+nodeId+" sectionid: "+sectionid);
        var _rowcounter = $("#_rowcounter").val();
        if (type == undefined) {
            var html = `<div class="list-row" id="` + nodeId + `_` + rowid + `"><div class="list-btn-text">Default row</div><div class="list-description-text" id="desc` + rowid + `"></div></div>`;
            $("#" + nodeId + " .list-section:eq(" + section_id + ")").append(html);
            $("#row_text" + rowid).trigger("keyup");
            if ($("#" + nodeId + " .output").length < _rowcounter) {
                editor.addNodeOutput(nodeid);
            }
        }
        else {
            var html = `<div class="list-section" id="section_` + sectionid + `"><div class="list-section-text">Section</div><div class="list-row" id="` + nodeId + `_` + rowid + `"><div class="list-btn-text">Default row</div><div class="list-description-text" id="desc` + rowid + `"></div></div></div>`;
            $("#" + nodeId + " .button-contents").append(html);
            $("#row_text" + rowid).trigger("keyup");
            if ($("#" + nodeId + " .output").length < _rowcounter) {
                editor.addNodeOutput(nodeid);
            }
        }
    },
    removeOutputNodeByIdForList: function (nodeId, rowid) {
        var row_id = rowid - 1;
        var nodes = nodeId.split("-");
        var nodeid = nodes[1];
        var parentId = $("#" + nodeId + "_" + rowid).parent().attr("id");
        var parentids = parentId.split("_");
        parentid = parentids[1];
        var elementLength = $("#" + nodeId + " #" + parentId + " .list-row").length;
        var lastnodeoutputNumber = $("#" + nodeId + " .outputs .output").length;
        //console.log("nodeid:"+nodeId+" sectionid:"+parentId+"rowsid:"+rowid+"outputnode:"+lastnodeoutputNumber);
        var _rowcounter = $("#_counter").val();
        if (elementLength == 1) {
            $("#" + nodeId + " #" + parentId).remove();//section
        } else {
            $("#" + nodeId + "_" + rowid).remove();//row
        }
        if ($("#" + nodeId + " .output").length > _rowcounter) {
            editor.removeNodeOutput(nodeid, "output_" + lastnodeoutputNumber);
        }
    },
    removeOutputNodeByIdForSectionList: function (nodeId, sectionId) {
        var nodes = nodeId.split("-");
        var nodeid = nodes[1];
        $("#" + nodeId + " #section_" + sectionId + " .list-row").each(function () {
            lastnodeoutputNumber = $("#" + nodeId + " .outputs .output").length;
            $(this).remove();
            editor.removeNodeOutput(nodeid, "output_" + lastnodeoutputNumber);
            //console.log("output_"+lastnodeoutputNumber);
        });
        $("#" + nodeId + " #section_" + sectionId).remove();
    },
    resetNode: function (nodeid, type) {
        var nodes = nodeid.split("-");
        var node_id = nodes[1];
        $("#" + nodeid + " .title-box .nodetitle").remove();
        switch (type) {
            case "Button":
                $("#" + nodeid + " .button-header-text").empty();
                $("#" + nodeid + " .button-body-text").html('Ask a question here');
                $("#" + nodeid + " .button-footer-text").empty();
                $("#" + nodeid + " .button-btn-text:eq(0)").html('Answer 1');
                //console.log(node_id);
                if ($("#" + nodeid + " .button-btn-text:eq(1)").hasClass('item-hide') == false) {
                    editor.removeNodeOutput(node_id, "output_2");
                    $("#" + nodeid + " .button-btn-text:eq(1)").empty().addClass('item-hide');
                }
                if ($("#" + nodeid + " .button-btn-text:eq(2)").hasClass('item-hide') == false) {
                    editor.removeNodeOutput(node_id, "output_2");
                    $("#" + nodeid + " .button-btn-text:eq(2)").empty().addClass('item-hide');
                }
                break;
            case "List":
                $("#" + nodeid + " .list-section:gt(0)").remove();
                $("#" + nodeid + " #section_1 .list-row:gt(0)").remove();
                $("#" + nodeid + " #section_1 .list-body-text").html('Ask a question here');
                $("#" + nodeid + " .list-btn-menu").html('Menu here');
                $("#" + nodeid + " #section_1 .list-section-text").html('Section');
                $("#" + nodeid + " #section_1 .list-footer-text").empty();
                $("#" + nodeid + " #section_1 .list-header-text").empty();
                //console.log(node_id);
                $("#" + nodeid + " .outputs .output:gt(0)").each(function () {
                    lastnodeoutputNumber = $("#" + nodeid + " .outputs .output").length;
                    editor.removeNodeOutput(node_id, "output_" + lastnodeoutputNumber);
                });
                break;
            case "Message":
                $("#" + nodeid + " .box").empty();
                break;
            case "Question":
                $("#" + nodeid + " .question-text").empty();
                $("#" + nodeid + " .button-btn-text").remove();
                $("#" + nodeid + " .outputs .output:gt(0)").each(function () {
                    lastnodeoutputNumber = $("#" + nodeid + " .outputs .output").length;
                    editor.removeNodeOutput(node_id, "output_" + lastnodeoutputNumber);
                });
                break;
            case "Webhook":
                $("#" + nodeid + " .webhook-text").empty();
                $("#" + nodeid + " .button-btn-text").remove();
                $("#" + nodeid + " .outputs .output:gt(0)").each(function () {
                    lastnodeoutputNumber = $("#drawflow #" + nodeid + " .outputs .output").length;
                    editor.removeNodeOutput(node_id, "output_" + lastnodeoutputNumber);
                });
                break;

            case "Catalogue":
                $("#" + nodeid + " .catalog-product-type-text").empty();
                $("#" + nodeid + " .catalog-header-text").empty();
                $("#" + nodeid + " .catalog-body-text").empty();
                $("#" + nodeid + " .catalog-footer-text").empty();
                $("#" + nodeid + " .catalog-section-text").empty();

                break;
            case "CataloguePayment":
                $("#" + nodeid + " .catalog-payment-type-text").empty();
                $("#" + nodeid + " .catalog-payment-header-text").empty();
                $("#" + nodeid + " .catalog-payment-body-text").empty();
                $("#" + nodeid + " .catalog-payment-footer-text").empty();

                break;
        }
    },
    Export: function () {
        var jsondata = JSON.stringify(editor.export());
        //console.log(jsondata);
        $("#_flowdata").val(jsondata);
        $("#flowBuilderForm").submit();
        if ($(".switcher-wrapper").hasClass("switcher-toggled") == true) {
            $(".switcher-wrapper").toggleClass("switcher-toggled");
            $("#drawflow-right-panel").html('');
        }
    },
    TestBot: function () {
        var flowId = $("#_hflowid").val();
        wait();
        $.get("/test-chat-bot?flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
            removeWait();
        })
    },
    fullscreen: function () {
        console.log($(window).height());
        $(".email-wrapper").css({
            'z-index': 99,
            position: 'fixed',
            width: ($(window).width() + 20) + 'px',
            height: $(window).height() + "px",
            top: 0,
            left: 0,
        });
    },
    Exitfullscreen: function () {
        $(".email-wrapper").css({
            'z-index': 16,
            position: '',
            width: '99%',
            height: '78vh',
            top: 0,
            left: 0
        });
    },
    showConnectionReport: function () {
        var flowId = $("#_hflowid").val();
        wait();
        $.get("/show-connection-report?flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
            removeWait();
        })
    }
}