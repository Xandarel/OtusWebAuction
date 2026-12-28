import {useEffect, useState} from "react";
import {useLocation, useParams} from "react-router";
import {apiFetch, apiUrl, readErrorMessage} from "../api.ts";
import {type LotDto} from "../interfaces/LotInterface.ts";

const priceFormat = new Intl.NumberFormat('ru-RU', {
    minimumFractionDigits: 0,
    maximumFractionDigits: 2,
});

function formatPrice(value: number | null): string {
    return value === null ? '—' : `${priceFormat.format(value)}\u00a0₽`;
}

function lotFromState(state: unknown, id: string | undefined): LotDto | null {
    if (id === undefined || typeof state !== 'object' || state === null) {
        return null;
    }

    const lot = state as LotDto;
    if (typeof lot.id !== 'number' || String(lot.id) !== id) {
        return null;
    }

    return lot;
}

function LotPage() {
    const {id} = useParams();
    const location = useLocation();
    const passedLot = lotFromState(location.state, id);
    const [fetchedLot, setFetchedLot] = useState<LotDto | null>(null);
    const [error, setError] = useState<string | null>(null);
    const [loading, setLoading] = useState(passedLot === null);

    const lot = passedLot ?? fetchedLot;

    useEffect(() => {
        if (id === undefined || passedLot !== null) {
            return;
        }

        let cancelled = false;

        async function loadLot() {
            try {
                setLoading(true);
                setError(null);
                const response = await apiFetch(`/Lot/GetLot/${id}`);
                if (!response.ok) {
                    if (!cancelled) {
                        setFetchedLot(null);
                        setError(await readErrorMessage(response, 'Не удалось загрузить лот'));
                    }
                    return;
                }

                const data: LotDto = await response.json();
                if (!cancelled) {
                    setFetchedLot(data);
                }
            } catch {
                if (!cancelled) {
                    setFetchedLot(null);
                    setError('Сервер недоступен');
                }
            } finally {
                if (!cancelled) {
                    setLoading(false);
                }
            }
        }

        void loadLot();

        return () => {
            cancelled = true;
        };
    }, [id, passedLot]);

    if (id === undefined) {
        return <p className="lot-status">Лот не найден</p>;
    }

    if (passedLot === null && loading) {
        return <p className="lot-status">Загрузка...</p>;
    }

    if (error !== null) {
        return <p className="lot-status">{error}</p>;
    }

    if (lot === null) {
        return <p className="lot-status">Лот не найден</p>;
    }

    return (
        <article className="lot-page">
            <div className="lot-page-media">
                {lot.coverImageUrl !== null && (
                    <img src={apiUrl(lot.coverImageUrl)} alt={lot.name ?? 'Лот'} />
                )}
            </div>
            <h1>{lot.name ?? 'Без названия'}</h1>
            <p className="lot-page-price">{formatPrice(lot.startPrice)}</p>
            {lot.description !== null && <p>{lot.description}</p>}
            <dl className="lot-page-meta">
                <div>
                    <dt>Статус</dt>
                    <dd>{lot.status}</dd>
                </div>
                <div>
                    <dt>Цена выкупа</dt>
                    <dd>{formatPrice(lot.buyoutPrice)}</dd>
                </div>
                <div>
                    <dt>Минимальный шаг</dt>
                    <dd>{formatPrice(lot.minStep)}</dd>
                </div>
                {lot.endAt !== null && (
                    <div>
                        <dt>Окончание торгов</dt>
                        <dd>{new Date(lot.endAt).toLocaleString('ru-RU')}</dd>
                    </div>
                )}
            </dl>
            {lot.images.length > 0 && (
                <div className="lot-page-gallery">
                    {lot.images.map(image => (
                        <img key={image.id} src={apiUrl(image.url)} alt="" />
                    ))}
                </div>
            )}
        </article>
    );
}

export default LotPage;
