// Fills the State and City selects of the admin "New restaurant" form from a public country API.
// The states come from the country typed in Input.Country; the cities come from the chosen state.
// A value the server already has (after a failed post) is kept and selected again.
// Server validation still checks the posted values. No inline script (CSP).
(function () {
  "use strict";

  var API = "https://countriesnow.space/api/v0.1/countries";

  var stateSelect = document.querySelector("[data-address-state]");
  var citySelect = document.querySelector("[data-address-city]");
  var countryInput = document.querySelector('[name="Input.Country"]');
  if (!stateSelect || !citySelect || !countryInput) return;

  var status = document.querySelector("[data-address-status]");
  var stateRequest = 0;
  var cityRequest = 0;

  function post(path, body) {
    return fetch(API + path, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(body),
      credentials: "omit"
    }).then(function (response) {
      if (!response.ok) throw new Error("HTTP " + response.status);
      return response.json();
    }).then(function (json) {
      if (json.error) throw new Error(json.msg || "The address service returned an error.");
      return json.data;
    });
  }

  function setStatus(text) {
    if (status) status.textContent = text || "";
  }

  // Replaces the options of a select. The placeholder is first, then the names, then the kept value if the list lacks it.
  function fill(select, placeholder, names, keep) {
    select.textContent = "";

    var first = document.createElement("option");
    first.value = "";
    first.textContent = placeholder;
    select.appendChild(first);

    names.forEach(function (name) {
      var option = document.createElement("option");
      option.value = name;
      option.textContent = name;
      select.appendChild(option);
    });

    if (keep && names.indexOf(keep) === -1) {
      var kept = document.createElement("option");
      kept.value = keep;
      kept.textContent = keep;
      select.appendChild(kept);
    }

    select.value = keep || "";
  }

  function sortedNames(list) {
    return list.slice().sort(function (a, b) { return a.localeCompare(b); });
  }

  function loadCities(keepCity) {
    var country = countryInput.value.trim();
    var state = stateSelect.value;
    var request = ++cityRequest;

    if (!country || !state) {
      fill(citySelect, "Choose a state first", [], "");
      setStatus("");
      return;
    }

    fill(citySelect, "Loading cities...", [], "");
    citySelect.disabled = true;
    setStatus("");

    post("/state/cities", { country: country, state: state })
      .then(function (cities) {
        if (request !== cityRequest) return;
        citySelect.disabled = false;
        var names = Array.isArray(cities) ? sortedNames(cities) : [];
        fill(citySelect, names.length ? "Choose a city" : "No cities found for this state", names, keepCity);
        if (!names.length) setStatus("Pick another state, or ask for the city to be added.");
      })
      .catch(function () {
        if (request !== cityRequest) return;
        citySelect.disabled = false;
        fill(citySelect, "Cities could not be loaded", [], keepCity);
        setStatus("Could not load cities. Check the connection and choose the state again.");
      });
  }

  function loadStates(keepState, keepCity) {
    var country = countryInput.value.trim();
    var request = ++stateRequest;

    if (!country) {
      stateSelect.disabled = false;
      fill(stateSelect, "Type the country first", [], "");
      fill(citySelect, "Choose a state first", [], "");
      setStatus("");
      return;
    }

    stateSelect.disabled = true;
    fill(stateSelect, "Loading states...", [], "");
    setStatus("");

    post("/states", { country: country })
      .then(function (data) {
        if (request !== stateRequest) return;
        stateSelect.disabled = false;
        var states = data && Array.isArray(data.states) ? data.states.map(function (s) { return s.name; }) : [];
        var names = sortedNames(states);
        fill(stateSelect, names.length ? "Choose a state" : "No states found for this country", names, keepState);
        if (keepState) loadCities(keepCity);
        else fill(citySelect, "Choose a state first", [], "");
      })
      .catch(function () {
        if (request !== stateRequest) return;
        stateSelect.disabled = false;
        fill(stateSelect, "States could not be loaded", [], keepState);
        fill(citySelect, "Choose a state first", [], keepCity);
        setStatus("Could not load states. Check the connection and change the country to try again.");
      });
  }

  // The state the user picks: the city list follows it
  stateSelect.addEventListener("change", function () {
    loadCities("");
  });

  // A new country starts again with its own states
  countryInput.addEventListener("change", function () {
    loadStates("", "");
  });

  // First load: keep the values the server already had
  loadStates(stateSelect.getAttribute("data-selected") || "", citySelect.getAttribute("data-selected") || "");
})();
