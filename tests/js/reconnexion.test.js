import { beforeEach, describe, expect, it, vi } from 'vitest';
import { fauxElement } from './faux-dom.js';

// La fenêtre « reconnexion » du casino Blazor, quand le serveur ne répond plus.
let fenetre;
let boutons;
let page;
let blazor;
let remplacement;

beforeEach(async () => {
  remplacement = vi.fn();
  fenetre = fauxElement({ showModal: vi.fn(), close: vi.fn(), classList: { replace: remplacement } });
  boutons = { 'components-reconnect-button': fauxElement(), 'components-resume-button': fauxElement() };
  page = {
    ecouteurs: new Set(),
    visibilityState: 'visible',
    getElementById: (id) => boutons[id] ?? fenetre,
    addEventListener(_, ecouteur) { this.ecouteurs.add(ecouteur); },
    removeEventListener(_, ecouteur) { this.ecouteurs.delete(ecouteur); },
  };
  blazor = { reconnect: vi.fn(async () => true), resumeCircuit: vi.fn(async () => true) };
  vi.stubGlobal('document', page);
  vi.stubGlobal('location', { reload: vi.fn() });
  vi.stubGlobal('Blazor', blazor);
  vi.resetModules();
  await import('../../easteregg/casino/Casino.Server/Components/Layout/ReconnectModal.razor.js');
});

const etat = (state) => fenetre.declencher('components-reconnect-state-changed', { detail: { state } });
const reessayer = () => boutons['components-reconnect-button'].declencher('click');
const reprendre = () => boutons['components-resume-button'].declencher('click');
const redevenirVisible = () => Promise.all([...page.ecouteurs].map((ecouteur) => ecouteur()));

describe('fenêtre de reconnexion', () => {
  it('suit les états annoncés par Blazor', () => {
    etat('show');
    etat('hide');
    etat('rejected');
    etat('inconnu');

    expect(fenetre.showModal).toHaveBeenCalledOnce();
    expect(fenetre.close).toHaveBeenCalledOnce();
    expect(location.reload).toHaveBeenCalledOnce();
  });

  it("réessaie quand l'onglet redevient visible après un échec", async () => {
    etat('failed');
    page.visibilityState = 'hidden';
    await redevenirVisible();
    expect(blazor.reconnect).not.toHaveBeenCalled();

    page.visibilityState = 'visible';
    await redevenirVisible();
    expect(blazor.reconnect).toHaveBeenCalledOnce();
    expect(page.ecouteurs.size).toBe(0);
  });

  it('ne fait rien de plus quand la reconnexion réussit', async () => {
    await reessayer();

    expect(blazor.resumeCircuit).not.toHaveBeenCalled();
    expect(location.reload).not.toHaveBeenCalled();
  });

  it('reprend la session, ou recharge la page si elle est perdue', async () => {
    blazor.reconnect.mockResolvedValue(false);
    await reessayer();
    expect(fenetre.close).toHaveBeenCalledOnce();

    blazor.resumeCircuit.mockResolvedValue(false);
    await reessayer();
    expect(location.reload).toHaveBeenCalledOnce();
  });

  it('attend le retour du serveur quand il est injoignable', async () => {
    blazor.reconnect.mockRejectedValue(new Error('hors ligne'));

    await reessayer();

    expect(page.ecouteurs.size).toBe(1);
  });

  it('reprend une session en pause', async () => {
    await reprendre();
    expect(location.reload).not.toHaveBeenCalled();

    blazor.resumeCircuit.mockResolvedValue(false);
    await reprendre();
    expect(location.reload).toHaveBeenCalledOnce();

    blazor.resumeCircuit.mockRejectedValue(new Error('perdu'));
    await reprendre();
    expect(remplacement).toHaveBeenCalledWith('components-reconnect-paused', 'components-reconnect-resume-failed');
  });
});
