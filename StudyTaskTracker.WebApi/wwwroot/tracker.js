const $ = selector => document.querySelector(selector);
const auth = $("#auth");
const editor = $("#editor");
const dialog = $("dialog");
const tabs = document.querySelectorAll("[data-filter]");
const longDate = new Intl.DateTimeFormat("en", { weekday: "long", month: "long", day: "numeric" });
const shortDate = new Intl.DateTimeFormat("en", { month: "short", day: "numeric", year: "numeric" });

let registering = false;
let summary;
let selectedCourse = "";
let status = "total";
let editing;
let requestNumber = 0;

async function api(path, method = "GET", data) {
  const options = { method };
  if (data) {
    options.headers = { "Content-Type": "application/json" };
    options.body = JSON.stringify(data);
  }
  const response = await fetch("/api/" + path, options);
  if (response.status === 401 && path !== "auth/login") {
    showSignIn();
    throw new Error(path === "auth/me" ? "" : "Please sign in again.");
  }
  if (!response.ok) {
    const problem = await response.json().catch(() => ({}));
    const messages = Object.values(problem.errors ?? {}).flat();
    throw new Error(messages.join(" ") || problem.title || "Request failed. Please try again.");
  }
  return response.status === 204 ? null : response.json();
}

function showError(error) {
  const output = dialog.open ? $("#editor .error") : $("#notice");
  output.textContent = error.message;
  $("#retry").hidden = !$("#dashboard").hidden || !$("#welcome").hidden;
}

function setRegistrationMode(enabled) {
  registering = enabled;
  $("#welcome-title").textContent = enabled ? "Create an account" : "Sign in";
  $("#auth-intro").textContent = enabled
    ? "Choose a username of 3–30 characters and a password of at least 8 characters."
    : "Access your coursework and deadlines.";
  auth.elements.password.autocomplete = enabled ? "new-password" : "current-password";
  auth.elements.password.value = "";
  $("#auth .error").textContent = "";
  $("#auth .primary").textContent = enabled ? "Create account" : "Sign in";
  $("#switch").textContent = enabled ? "Sign in instead" : "Create an account";
}

function showSignIn() {
  requestNumber++;
  clearTimeout(searchTimer);
  dialog.close();
  editor.reset();
  editing = null;
  summary = null;
  $("#dashboard").hidden = $("#account").hidden = true;
  $("#retry").hidden = true;
  $("#search").value = "";
  $("#username").textContent = $("#notice").textContent = "";
  $("#tasks").replaceChildren();
  $("#courses").replaceChildren();
  $("#course-names").replaceChildren();
  auth.reset();
  setRegistrationMode(false);
  $("#welcome").hidden = false;
}

async function showDashboard(account) {
  auth.reset();
  $("#retry").hidden = true;
  $("#welcome").hidden = true;
  $("#username").textContent = account.username;
  $("#account").hidden = false;
  $("#search").value = "";
  $("#sort").value = "DueDate";
  selectedCourse = "";
  status = "total";
  await refresh();
}

$("#switch").onclick = () => setRegistrationMode(!registering);
auth.onsubmit = async event => {
  event.preventDefault();
  const credentials = Object.fromEntries(new FormData(auth));
  $("#auth .error").textContent = "";
  $("#auth .primary").disabled = $("#switch").disabled = true;
  try {
    if (registering) {
      await api("auth/register", "POST", credentials);
      setRegistrationMode(false);
    }
    const account = await api("auth/login", "POST", credentials);
    await showDashboard(account);
  } catch (error) {
    if ($("#welcome").hidden) showError(error);
    else $("#auth .error").textContent = error.message;
  } finally {
    $("#auth .primary").disabled = $("#switch").disabled = false;
  }
};

$("#logout").onclick = async () => {
  try {
    await api("auth/logout", "POST");
    showSignIn();
  } catch (error) {
    showError(error);
  }
};

function renderCourses() {
  const percent = summary.total ? Math.round(100 * summary.completed / summary.total) : 0;
  $("#today").dateTime = summary.asOf;
  $("#today").textContent = longDate.format(new Date(summary.asOf + "T12:00:00"));
  $("#percent").textContent = percent + "%";
  $(".ring").style.setProperty("--progress", percent + "%");
  $("#completed").textContent = summary.completed + " of " + summary.total + " tasks done";

  $("#courses").replaceChildren();
  $("#course-names").replaceChildren();
  for (const item of [summary, ...summary.courses]) {
    const name = item.course ?? "";
    const button = document.createElement("button");
    button.type = "button";
    button.setAttribute("aria-pressed", name === selectedCourse);
    const label = document.createElement("span");
    label.textContent = name || "All courses";
    const count = document.createElement("small");
    count.textContent = item.completed + " / " + item.total;
    count.title = "Completed / total";
    button.append(label, count);
    button.onclick = () => {
      selectedCourse = name;
      filterTasks();
    };
    $("#courses").append(button);
    if (name) $("#course-names").append(new Option(name));
  }
}

function renderTask(task) {
  const row = $("#row").content.firstElementChild.cloneNode(true);
  const check = row.querySelector("input");
  check.checked = task.isCompleted;
  check.setAttribute("aria-label", "Completed: " + task.title);
  check.onchange = async () => {
    check.disabled = true;
    try {
      await api("tasks/" + task.id + "/completion", "PATCH", { isCompleted: check.checked });
      await refresh();
    } catch (error) {
      check.checked = task.isCompleted;
      showError(error);
    } finally {
      check.disabled = false;
    }
  };
  row.querySelector("strong").textContent = task.title;
  row.querySelector("small").textContent = task.course;
  row.querySelector(".details").onclick = row.querySelector(".edit").onclick = () => editTask(task);
  const due = row.querySelector("time");
  due.dateTime = task.dueDate;
  due.textContent = task.dueDate === summary.asOf ? "Today" : shortDate.format(new Date(task.dueDate + "T12:00:00"));
  if (!task.isCompleted && task.dueDate < summary.asOf) due.className = "late";
  return row;
}

async function refresh() {
  // A slower response from an earlier search must not replace the current list.
  const current = ++requestNumber;
  const query = new URLSearchParams({ sort: $("#sort").value });
  const search = $("#search").value.trim();
  if (search) query.set("search", search);
  if (selectedCourse) query.set("course", selectedCourse);
  if (status !== "total") query.set("isCompleted", status === "completed");
  const [results, report] = await Promise.all([
    api("tasks?" + query),
    api("tasks/summary")
  ]);
  if (current !== requestNumber) return;

  summary = report;
  const counts = summary.courses.find(item => item.course === selectedCourse) ?? summary;
  for (const tab of tabs) {
    tab.setAttribute("aria-pressed", tab.dataset.filter === status);
    tab.querySelector("span").textContent = counts[tab.dataset.filter];
  }
  renderCourses();
  const visible = status === "overdue" ? results.filter(task => task.dueDate < summary.asOf) : results;
  $("#tasks").replaceChildren(...visible.map(renderTask));
  $("#empty").hidden = visible.length > 0;
  $("#empty").textContent = summary.total ? "No tasks match these filters." : "Add your first task to get started.";
  $("#dashboard").hidden = false;
  $("#notice").textContent = "";
}

function filterTasks() {
  refresh().catch(showError);
}

for (const tab of tabs) {
  tab.onclick = () => {
    status = tab.dataset.filter;
    filterTasks();
  };
}
$("#sort").onchange = filterTasks;
let searchTimer;
$("#search").oninput = () => {
  clearTimeout(searchTimer);
  searchTimer = setTimeout(filterTasks, 180);
};

function editTask(task) {
  editing = task;
  $("#edit-title").textContent = task ? "Edit task" : "Add task";
  editor.elements.title.value = task?.title ?? "";
  editor.elements.course.value = task?.course ?? selectedCourse;
  editor.elements.dueDate.value = task?.dueDate ?? summary.asOf;
  $("#editor .error").textContent = "";
  $("#fields").hidden = $("#fields").disabled = false;
  $("#remove").hidden = !task;
  $("#confirmation").hidden = true;
  $("#editor .primary").textContent = "Save task";
  dialog.showModal();
  editor.elements.title.focus();
}

$("#add").onclick = () => editTask(null);
$("#cancel").onclick = () => dialog.close();
$("#remove").onclick = () => {
  $("#edit-title").textContent = "Delete task?";
  $("#fields").hidden = $("#fields").disabled = $("#remove").hidden = true;
  $("#confirmation").textContent = "This will permanently delete “" + editing.title + "”.";
  $("#confirmation").hidden = false;
  $("#editor .primary").textContent = "Delete task";
  $("#cancel").focus();
};

editor.onsubmit = async event => {
  event.preventDefault();
  const data = Object.fromEntries(new FormData(editor));
  const path = editing ? "tasks/" + editing.id : "tasks";
  $("#editor .primary").disabled = true;
  try {
    if (!$("#confirmation").hidden) {
      await api(path, "DELETE");
    } else if (editing) {
      await api(path, "PUT", { ...data, isCompleted: editing.isCompleted });
    } else {
      await api(path, "POST", data);
      $("#search").value = "";
      selectedCourse = "";
      status = "total";
    }
    dialog.close();
    await refresh();
  } catch (error) {
    showError(error);
  } finally {
    $("#editor .primary").disabled = false;
  }
};

async function checkSession() {
  try {
    const account = await api("auth/me");
    if (!$("#dashboard").hidden && $("#username").textContent === account.username) {
      await refresh();
    } else {
      showSignIn();
      await showDashboard(account);
    }
  } catch (error) {
    showError(error);
  }
}

// Swagger and the dashboard share a cookie. A different tab may have switched users.
document.addEventListener("visibilitychange", () => {
  if (!document.hidden && !$("#dashboard").hidden) checkSession();
});
$("#retry").onclick = checkSession;
checkSession();
