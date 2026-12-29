//Function for setting datagrid header height when using vertical header text. Decided not to use vertical header text in the end.
function setHeaderHeight(args) {

    var textWidth = document.querySelector(".vertical-header > div").scrollWidth; // Obtain the width of the headerText content.
    var header = document.querySelectorAll(".e-columnheader");
    for (var i = 0; i < header.length; i++) {
        (header.item(i)).style.height = textWidth + 'px'; // Assign the obtained textWidth as the height of the column header.
    }

    //Test
    //confirm("Press a button!");
}

function jsTestFunc() {
    confirm("Press a button!");
}

function getWindowDimensions() {
    return {
        width: window.innerWidth,
        height: window.innerHeight
    };
};

// Syncfusion measures the chart on window resize. Opening a push sidebar
// changes only the available content width, including during its transition.
customElements.define('comparison-chart', class extends HTMLElement {
    connectedCallback() {
        this.observer = new ResizeObserver(() => {
            cancelAnimationFrame(this.frame);
            this.frame = requestAnimationFrame(() => {
                const chart = this.querySelector('svg[id$="_svg"]');
                if (chart && Math.abs(chart.getBoundingClientRect().width - this.clientWidth) > 1) {
                    window.dispatchEvent(new Event('resize'));
                }
            });
        });
        this.observer.observe(this);
    }

    disconnectedCallback() {
        this.observer.disconnect();
        cancelAnimationFrame(this.frame);
    }
});
