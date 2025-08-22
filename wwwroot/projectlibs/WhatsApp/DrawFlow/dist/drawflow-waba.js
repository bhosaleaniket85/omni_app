//window.addEventListener("DOMContentLoaded", () => {
//    document.getElementById("toggle").addEventListener("click", () => {
//        debugger;
//        const sidebarEl = document.getElementsByClassName("sidebar")[0];
//        sidebarEl.classList.toggle("isHidden");
//        document.getElementById("toggle").innerHTML = sidebarEl.classList.contains("isHidden") ? "Show Sidebar" : "Hide Sidebar";
//    });
//});

var offCanEventAction = document.getElementById('offCanEventAction')


try {
    MicroModal.init({
        awaitCloseAnimation: true,
        onShow: function (modal) {
            // do something when modal opens
        },
        onClose: function (modal) {
            // do something when modal closes
        }
    });
}
catch (e) {
    console.log('micromodal error: ', e);
}

var id = document.getElementById("drawflow");
const editor = new Drawflow(id);
editor.  = true;
//const dataToImport = { "drawflow": { "Home": { "data": { "2": { "id": 2, "name": "sendmessage", "data": {}, "class": "sendmessage", "html": "Welcome Messages", "typenode": false, "inputs": { "input_1": { "connections": [] } }, "outputs": { "output_1": { "connections": [] } }, "pos_x": 283, "pos_y": 190 } } } } }
//editor.start();
//editor.import(dataToImport);
editor.start();



//var setquestion = '<div><div class="title-box"><i class="fa-solid fa-flag-checkered"></i><span> Initiate When</span></div><div class="box"><div class="message"> <p id="">This is an event that Initiate your bot. <div id="dvBotTriggerKeywords" class="myCustomDiv"></div> Click to add action.</p></div><div class="button-contents"><div class="d-grid mx-auto"><button id="btnNewEvent" class="btn btn btn-secondary" onclick="OnNewEventClick()" type="button"> On Event</button></div></div></div></div>';
//editor.addNode('Initiate When', 0, 1, 60, 130, 'Initiate When', {}, setquestion);

//editor.addNode(name, inputs, outputs, posx, posy, class, data, html);
/*editor.addNode('welcome', 0, 0, 50, 50, 'welcome', {}, welcome );
editor.addModule('Other');
editor.import(dataToImport);
*/


// Events!
editor.on('nodeCreated', function (id) {
    console.log("Node created " + id);
})

editor.on('nodeRemoved', function (id) {
    console.log("Node removed " + id);
})

editor.on('nodeSelected', function (data) {
    console.log("Node selected " + data.id);
})

editor.on('moduleCreated', function (name) {
    console.log("Module Created " + name);
})

editor.on('moduleChanged', function (name) {
    console.log("Module Changed " + name);
})

editor.on('connectionCreated', function (connection) {
    console.log('Connection created');
    console.log(connection);
})

editor.on('connectionRemoved', function (connection) {
    console.log('Connection removed');
    console.log(connection);
})

editor.on('mouseMove', function (position) {
    //console.log('Position mouse x:' + position.x + ' y:' + position.y);
})

editor.on('nodeMoved', function (id) {
    console.log("Node moved " + id);
})

editor.on('zoom', function (zoom) {
    //console.log('Zoom level ' + zoom);
})

editor.on('translate', function (position) {
    // console.log('Translate x:' + position.x + ' y:' + position.y);
})

editor.on('addReroute', function (id) {
    console.log("Reroute added " + id);
})

editor.on('removeReroute', function (id) {
    console.log("Reroute removed " + id);
})

/* DRAG EVENT */

/* Mouse and Touch Actions */

var elements = document.getElementsByClassName('drag-drawflow');
for (var i = 0; i < elements.length; i++) {
    elements[i].addEventListener('touchend', drop, false);
    elements[i].addEventListener('touchmove', positionMobile, false);
    elements[i].addEventListener('touchstart', drag, false);
}

var mobile_item_selec = '';
var mobile_last_move = null;
function positionMobile(ev) {
    mobile_last_move = ev;
}

function allowDrop(ev) {
    ev.preventDefault();
}

function drag(ev) {
    if (ev.type === "touchstart") {
        mobile_item_selec = ev.target.closest(".drag-drawflow").getAttribute('data-node');
    } else {
        ev.dataTransfer.setData("node", ev.target.getAttribute('data-node'));
    }
}

function drop(ev) {
    debugger;
    if (ev.type === "touchend") {
        var parentdrawflow = document.elementFromPoint(mobile_last_move.touches[0].clientX, mobile_last_move.touches[0].clientY).closest("#drawflow");
        if (parentdrawflow != null) {
            addNodeToDrawFlow(mobile_item_selec, mobile_last_move.touches[0].clientX, mobile_last_move.touches[0].clientY);
        }
        mobile_item_selec = '';
    } else {
        ev.preventDefault();
        var data = ev.dataTransfer.getData("node");
        addNodeToDrawFlow(data, ev.clientX, ev.clientY);
    }

}

function addNodeToDrawFlow(name, nodeHtml, pos_x, pos_y, numin = 1, numout = 1) {
    debugger;
    if (editor.editor_mode === 'fixed') {
        return false;
    }
    pos_x = pos_x * (editor.precanvas.clientWidth / (editor.precanvas.clientWidth * editor.zoom)) - (editor.precanvas.getBoundingClientRect().x * (editor.precanvas.clientWidth / (editor.precanvas.clientWidth * editor.zoom)));
    pos_y = pos_y * (editor.precanvas.clientHeight / (editor.precanvas.clientHeight * editor.zoom)) - (editor.precanvas.getBoundingClientRect().y * (editor.precanvas.clientHeight / (editor.precanvas.clientHeight * editor.zoom)));
    editor.addNode(name, numin, numout, pos_x, pos_y, name, {}, nodeHtml);
    //set t=1 for outputnode and n=1 for inputnode
    //switch (name) {
    //    case 'setquestion':
    //        var setquestion = '<div class="title-box setquestion"><i class="bx bx-file"></i>&nbsp;Question</div ><div class="box"><div class="message"> </div><div class="button-contents"></div>';
    //        editor.addNode('setquestion', 1, 1, pos_x, pos_y, 'setquestion', {}, setquestion);
    //        break;
    //    case 'askquestionbutton':
    //        var askquestionbutton = '<div><div class="title-box askquestionbutton"><i class="bx bx-list-ul"></i>&nbsp;Ask Question Button</div ><div class="box"><div class="message">  <p>Ask a question here</p><input type = "button" df-button value ="Answer1"> </div><div class="button-contents"></div > ';
    //        editor.addNode('askquestionbutton', 1, 1, pos_x, pos_y, 'askquestionbutton', { /* "name": '' */ }, askquestionbutton);
    //        break;
    //    case 'askquestionlist':
    //        var askquestionlist = '<div><div class="title-box askquestionlist"><i class="bx bx-list-check"></i>&nbsp;List</div ><div class="box"><div class="message"><p>Ask a question here</p> <input type="button" df-button value="Menu here"></div><div class="button-contents"></div>';
    //        editor.addNode('askquestionlist', 1, 1, pos_x, pos_y, 'askquestionlist', { /* "channel": 'channel_3' */ }, askquestionlist);
    //        break;
    //    case 'sendmessage':
    //        var sendmessage = '<div><div class="title-box sendmessage"><i class="bx bx-envelope"></i>&nbsp;Messages</div ><div class="box"><div class="message"> </div><div class="button-contents"></div>';
    //        editor.addNode('sendmessage', 1, 1, pos_x, pos_y, 'sendmessage', {/*  "channel": 'channel_3' */ }, sendmessage);
    //        break;
    //    case 'setcondition':
    //        var setcondition = '<div><div class="title-box setcondition"><i class="bx bx-network-chart"></i>&nbsp;Condition</div ><div class="box"><div class="message"> <p>This is a condition content</p></div><div class="button-contents"></div>';
    //        editor.addNode('setcondition', 1, 1, pos_x, pos_y, 'setcondition', { "name": '' }, setcondition);
    //        break;
    //    case 'multicondition':
    //        var multicondition = '<div><div class="title-box multicondition"><i class="bx bx-vector"></i>&nbsp;Multi Condition</div ><div class="box"><div class="message">  <input type="button" df-button value="Default"><input type="button" df-button value="False"></div><div class="button-contents"></div>';
    //        editor.addNode('multicondition', 1, 1, pos_x, pos_y, 'multicondition', { /* "channel": 'channel_3' */ }, multicondition);
    //        break;
    //    case 'setwebhook':
    //        var setwebhook = '<div><div class="title-box setwebhook"><i class="bx bx-code-alt"></i>&nbsp;WebHook</div ><div class="box"><div class="message"> </div><div class="button-contents"></div>';
    //        editor.addNode('setwebhook', 1, 1, pos_x, pos_y, 'setwebhook', {}, setwebhook);
    //        break;
    //    case 'whatsapptemplate':
    //        var whatsapptemplate = '<div><div class="title-box whatsapptemplate"><i class="bx bxl-whatsapp"></i>&nbsp;Whatsapp Template</div ><div class="box"><div class="message"> </div><div class="button-contents"></div>';
    //        editor.addNode('whatsapptemplate', 1, 1, pos_x, pos_y, 'whatsapptemplate', {}, whatsapptemplate);
    //        break;
    //    case 'setcatalogue':
    //        var setcatalogue = '<div><div class="title-box setcatalogue"><i class="bx bxs-category-alt"></i>&nbsp;Catelogue</div ><div class="box"><div class="message"> </div><div class="button-contents"></div>';
    //        editor.addNode('setcatalogue', 1, 1, pos_x, pos_y, 'setcatalogue', {}, setcatalogue);
    //        break;
    //    default:
    //}
}


function GetWelcomeNode(triggerMessage) {
    //$('#dvBotTriggerKeywords').html("On Message contains like : " + bot.TriggerKeywords.replaceAll("|", ", "));
    return '<div><div class="title-box"><i class="fa-solid fa-flag-checkered"></i><span> Initiate When</span></div><div class="box"><div class="message"> <p id="">This is an event that Initiate your bot. <div id="dvBotTriggerKeywords" class="myCustomDiv">' + triggerMessage + '</div> Click to add/edit action.</p></div><div class="button-contents"><div class="d-grid mx-auto"><button id="btnNewEvent" class="btn btn btn-secondary" onclick="OnNewEventClick()" type="button"> On Event</button></div></div></div></div>';
}

var transform = '';
function showpopup(e) {
    debugger;
    e.target.closest(".drawflow-node").style.zIndex = "9999";
    e.target.children[0].style.display = "block";
    //document.getElementById("modalfix").style.display = "block";

    //e.target.children[0].style.transform = 'translate('+translate.x+'px, '+translate.y+'px)';
    transform = editor.precanvas.style.transform;
    editor.precanvas.style.transform = '';
    editor.precanvas.style.left = editor.canvas_x + 'px';
    editor.precanvas.style.top = editor.canvas_y + 'px';
    console.log(transform);

    //e.target.children[0].style.top  =  -editor.canvas_y - editor.container.offsetTop +'px';
    //e.target.children[0].style.left  =  -editor.canvas_x  - editor.container.offsetLeft +'px';
    editor.editor_mode = "fixed";

}

function closemodal(e) {
    e.target.closest(".drawflow-node").style.zIndex = "2";
    e.target.parentElement.parentElement.style.display = "none";
    //document.getElementById("modalfix").style.display = "none";
    editor.precanvas.style.transform = transform;
    editor.precanvas.style.left = '0px';
    editor.precanvas.style.top = '0px';
    editor.editor_mode = "edit";
}

function changeModule(event) {
    debugger;
    var all = document.querySelectorAll(".menu ul li");
    for (var i = 0; i < all.length; i++) {
        all[i].classList.remove('selected');
    }
    event.target.classList.add('selected');
}

function changeMode(option) {

    //console.log(lock.id);
    if (option == 'lock') {
        lock.style.display = 'none';
        unlock.style.display = 'block';
    } else {
        lock.style.display = 'block';
        unlock.style.display = 'none';
    }

}

//window.addEventListener("DOMContentLoaded", () => {
//    document.getElementById("btnNewEvent").addEventListener("click", () => {
//        debugger;
//        MicroModal.show('mdlNewEvent'); // [1]
//    });
//});
$('#multiple-select-custom-field').select2({
    theme: "bootstrap-5",
    width: $(this).data('width') ? $(this).data('width') : $(this).hasClass('w-100') ? '100%' : 'style',
    placeholder: $(this).data('placeholder'),
    closeOnSelect: false,
    tags: true
});
function OnNewEventClick() {
    debugger;
    //var botId = $("#botid").val();

    var botId = getUrlVars()["id"].replace('#', '');
    $('#dvControlFlow').html("<h3>Please wait...</h3>");
    debugger;
    $.ajax({
        type: "GET",
        url: "/WAMessage/WAChatBotFlowBuilder/GetTriggerEventAction?botId=" + botId,
        data: '',
        dataType: "html",
        success: function (response) {
            debugger;

            var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)

            bsOffcanvas.show()
            //offCanEventAction.show();
            $('#offcanvasLabel').html("Whatsapp Event Keyword");
            $('#dvControlFlow').html(response);
        },
        failure: function (response) {
            debugger;
            //alert(response.responseText);
        },
        error: function (xhr, ajaxOptions, thrownError) {
            debugger;
            //OpenDialogBox(id, PostBackData, RCSFlowId, parentId);
        }
    });
    //MicroModal.show('mdlNewEvent'); // [1]
    //MicroModal.close('modal-id'); // [2]
}



function LoadBotFlow() {
    var botId = getUrlVars()["id"].replace('#', '');
    //var obj = { botId: parseInt(botId) };
    AjaxCall('/WAMessage/WAChatBotFlowBuilder/GetChatBotFlow?botId=' + botId, 'POST').done(function (bot) {
        debugger;
        if (bot != null && bot != undefined) {
            welcomeTriggerKeyword = "No trigger message configured please configure any.";
            if (isNotEmptyOrNull(bot.TriggerKeywords)) {
                var welcomeTriggerKeyword = "On Message contains like : " + bot.TriggerKeywords.replaceAll("|", ", ");
            }
            var welcomeNodeHtml = GetWelcomeNode(welcomeTriggerKeyword);
            addNodeToDrawFlow("Welcome_trigger", welcomeNodeHtml, 140, 220,0);
        }
    }).fail(function (error) {
        alert(error.statusText);
    });
}


function isNotEmptyOrNull(value) {
    if (value) {
        return true;
    }
    return false;
}


