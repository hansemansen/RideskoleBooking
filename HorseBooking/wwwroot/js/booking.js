const dialog = document.querySelector("#booking");
const form = dialog.querySelector("form");
document.querySelector("#close-booking").onclick = () => dialog.close();

for (const button of document.querySelectorAll(".slot-action")) {
    button.onclick = () => {
        const slot = button.dataset;
        const cancelled = Number(slot.cancel) > 0;
        const single = Number(slot.single) > 0;
        const regular = Number(slot.fixed) > 0 && !cancelled;
        const free = !regular && !single;

        form.reset();
        form.elements.horseId.value = slot.horse;
        form.elements.hour.value = slot.hour;
        form.elements.targetId.value = single ? slot.single : cancelled ? slot.cancel : slot.fixed;
        dialog.querySelector("#slot-title").textContent = slot.title;
        const info = single ? "Enkelttime med " + slot.name : regular ? "Fast tid med " + slot.original : "Ledig tid";
        dialog.querySelector("#slot-info").textContent = info + (cancelled ? " · Afbud fra " + slot.original : "");
        dialog.querySelector("#choose-rider").hidden = !free;
        form.elements.riderId.disabled = !free;
        dialog.querySelector('[value="cancel"]').hidden = !regular;
        dialog.querySelector('[value="delete"]').hidden = !single;
        dialog.querySelector('[value="restore"]').hidden = !free || !cancelled;
        dialog.showModal();
    };
}
